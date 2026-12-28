/////////////////////////////////////////////////////////////////////
// Copyright (c) Autodesk, Inc. All rights reserved
// Written by Autodesk Partner Development
//
// Permission to use, copy, modify, and distribute this software in
// object code form for any purpose and without fee is hereby granted,
// provided that the above copyright notice appears in all copies and
// that both that copyright notice and the limited warranty and
// restricted rights notice below appear in all supporting
// documentation.
//
// AUTODESK PROVIDES THIS PROGRAM "AS IS" AND WITH ALL FAULTS.
// AUTODESK SPECIFICALLY DISCLAIMS ANY IMPLIED WARRANTY OF
// MERCHANTABILITY OR FITNESS FOR A PARTICULAR USE.  AUTODESK, INC.
// DOES NOT WARRANT THAT THE OPERATION OF THE PROGRAM WILL BE
// UNINTERRUPTED OR ERROR FREE.
/////////////////////////////////////////////////////////////////////

const express = require('express');
const { credentials, designAutomation }= require('../config');

const {
    BucketsApi,
    ObjectsApi,
    CommandsApi,
} = require('forge-apis');

const { OAuth } = require('./common/oauthImp');
const { downloadSharePointFolderFiles } = require('./common/sharepointImp');

const { 
    delay,
    getWorkitemStatus, 
    cancelWorkitem,
    exportExcel,
    importExcel,
    createBodyOfPublishCloudModel,
    workitemList 
} = require('./common/da4revitImp');

const SOCKET_TOPIC_WORKITEM = 'Workitem-Notification';
const Temp_Output_File_Name = 'RevitParams.xls';

let router = express.Router();

///////////////////////////////////////////////////////////////////////
/// Real-time log streaming endpoint called by Design Automation
///////////////////////////////////////////////////////////////////////
router.post('/da4revit/v1/log', (req, res) => {
    const { logKey, line } = req.body || {};
    if (line && global.MyApp && global.MyApp.SocketIo) {
        global.MyApp.SocketIo.emit('Workitem-Log', { logKey, line });
    }
    res.status(200).end();
});


///////////////////////////////////////////////////////////////////////
/// Middleware for obtaining a token for each request.
///////////////////////////////////////////////////////////////////////
router.use(async (req, res, next) => {
    const oauth = new OAuth(req.session);
    let credentials = await oauth.getInternalToken();
    let oauth_client = oauth.getClient();

    if(credentials ){
        req.oauth_client = oauth_client;
        req.oauth_token = credentials;
        next();
    }
});



///////////////////////////////////////////////////////////////////////
/// Export parameters to Excel from Revit
///////////////////////////////////////////////////////////////////////
router.get('/da4revit/v1/revit/excel', async (req, res, next) => {
    const inputJson = req.query;
    if ( inputJson === '' ) {
        res.status(400).end('make sure the input version id has correct value');
        return;
    }

    ////////////////////////////////////////////////////////////////////////////////
    // use 2 legged token for design automation
    const oauth = new OAuth(req.session);
    const oauth_client = oauth.get2LeggedClient();;
    const oauth_token = await oauth_client.authenticate();

    // create the temp output storage
    const bucketKey = credentials.client_id.toLowerCase() + '_designautomation';
    const opt = {
        bucketKey: bucketKey,
        policyKey: 'transient',
    }
    try {
        await new BucketsApi().createBucket(opt, {}, oauth_client, oauth_token);
    } catch (err) { // catch the exception while bucket is already there
    };

    try {
        // migrate to use new S3 upload API
        const objectApi = new ObjectsApi();
        var response = await objectApi.getS3UploadURL(bucketKey, Temp_Output_File_Name, { minutesExpiration: 60 }, oauth_client, oauth_token);
        const signedS3Info = {
            BucketKey: bucketKey,
            ObjectKey: Temp_Output_File_Name,
            UploadKey: response.body.uploadKey
        };
        let contentFiles = [];
        if (inputJson.itemUrl) {
            const projMatch = /^([^\s-]+)/.exec((inputJson.projectName || '').trim());
            const projectNumber = projMatch ? projMatch[1] : null;
            contentFiles = await getContentFolderFiles(
                inputJson.itemUrl,
                projectNumber,
                req.oauth_client,
                req.oauth_token
            );
            if (contentFiles.length > 0) {
                inputJson.contentFiles = contentFiles;
                console.log('Found Content folder files:', contentFiles.map(f => f.fileName));
            } else {
                console.log('No matching Excel files found in ACC Content folder.');
            }
        }
        const logKey = Date.now().toString(36) + Math.random().toString(36).slice(2, 8);
        if (designAutomation.webhook_url) {
            try {
                inputJson.logUrl = new URL('/api/aps/da4revit/v1/log', designAutomation.webhook_url).toString();
                inputJson.logKey = logKey;
            } catch (e) { }
        }
        const paramsKey = `params_${logKey}.json`;
        const paramsUploadRes = await objectApi.getS3UploadURL(bucketKey, paramsKey, { minutesExpiration: 60 }, oauth_client, oauth_token);
        await fetch(paramsUploadRes.body.urls[0], { method: 'PUT', body: JSON.stringify(inputJson) });
        await objectApi.completeS3Upload(bucketKey, paramsKey, { uploadKey: paramsUploadRes.body.uploadKey }, null, oauth_client, oauth_token);
        const paramsDownloadRes = await objectApi.getS3DownloadURL(bucketKey, paramsKey, { minutesExpiration: 60 }, oauth_client, oauth_token);
        inputJson._paramsFileUrl = paramsDownloadRes.body.url;
        let result = await exportExcel( inputJson, response.body.urls[0], signedS3Info, req.oauth_token, oauth_token);
        if (result === null || result.statusCode !== 200) {
            console.log('failed to export the excel file');
            res.status(500).end('failed to export the excel file');
            return;
        }
        console.log('Submitted the workitem: ' + result.body.id);

        const exportInfo = {
            "workItemId": result.body.id,
            "workItemStatus": result.body.status,
            "ExtraInfo": null, "logKey": logKey, "contentFiles": contentFiles.map(f => f.fileName)
        };
        res.status(200).end(JSON.stringify(exportInfo));
    } catch (err) {
        console.error('get exception while exporting parameters to Excel:', err);
        let workitemStatus = {
            'Status': "Failed"
        };
        global.MyApp.SocketIo.emit(SOCKET_TOPIC_WORKITEM, workitemStatus);
        res.status(500).json({ error: err?.message || err?.statusMessage || String(err) });
    }
});




///////////////////////////////////////////////////////////////////////
/// Import parameters from Excel to Revit Cloud Model
///
///////////////////////////////////////////////////////////////////////
router.post('/da4revit/v1/revit/excel', async (req, res, next) => {
    const inputExcUrl  = req.body.InputExcUrl; // input Url of Excel file
    const inputJson  = req.body.Data;    // input parameters for DA
    const fileItemId   = req.body.ItemUrl; // item url used to get info to pulish Revit cloud model.
    const fileItemName = req.body.FileItemName; // file name


    if ( inputJson === '' || inputExcUrl === '' || fileItemName === '' || fileItemId === '') {
        res.status(400).end('Missing input data');
        return;
    }

    const params = fileItemId.split('/');
    if( params.length < 3){
        res.status(400).end('input ItemUrl is not in correct format');
    }

    const resourceName = params[params.length - 2];
    if (resourceName !== 'items') {
        res.status(400).end('input ItemUrl is not an item');
        return;
    }

    const itemId = params[params.length - 1];
    const projectId = params[params.length - 3];

    try {
        const publishCloudModelBody = createBodyOfPublishCloudModel( itemId);
        ////////////////////////////////////////////////////////////////////////////////
        // use 2 legged token for design automation
        const oauth = new OAuth(req.session);
        const oauth_client = oauth.get2LeggedClient();;
        const oauth_token = await oauth_client.authenticate();

        // call to import Excel file to update parameters in Revit
        let result = await importExcel(inputExcUrl, inputJson, projectId, publishCloudModelBody, req.oauth_token, oauth_token);
        if (result === null || result.statusCode !== 200) {
            console.log('failed to import parameters to the revit cloud model');
            res.status(500).end('failed to import parameters to the revit cloud model');
            return;
        }
        console.log('Submitted the workitem: '+ result.body.id);
        const exportInfo = {
            "workItemId": result.body.id,
            "workItemStatus": result.body.status,
            "ExtraInfo": null, "logKey": logKey, "contentFiles": contentFiles.map(f => f.fileName)
        };
        res.status(200).end(JSON.stringify(exportInfo));

    } catch (err) {
        console.log('get exception while importing parameters from Excel '+err)
        let workitemStatus = {
            'Status': "Failed"
        };
        global.MyApp.SocketIo.emit(SOCKET_TOPIC_WORKITEM, workitemStatus);
        res.status(500).json({ error: err?.message || err?.statusMessage || String(err) });
    }
});


///////////////////////////////////////////////////////////////////////
/// Cancel the file workitem process if possible.
/// NOTE: This may not successful if the workitem process is already started
///////////////////////////////////////////////////////////////////////
router.delete('/da4revit/v1/revit/:workitem_id', async(req, res, next) =>{

    const workitemId = req.params.workitem_id;
    try {
        const oauth = new OAuth(req.session);
        const oauth_client = oauth.get2LeggedClient();;
        const oauth_token = await oauth_client.authenticate();
        await cancelWorkitem(workitemId, oauth_token.access_token);
        let workitemStatus = {
            'WorkitemId': workitemId,
            'Status': "Cancelled"
        };

        const workitem = workitemList.find( (item) => {
            return item.workitemId === workitemId;
        } )
        if( workitem === undefined ){
            console.log('the workitem is not in the list')
            return;
        }
        console.log('The workitem: ' + workitemId + ' is cancelled')
        let index = workitemList.indexOf(workitem);
        workitemList.splice(index, 1);

        global.MyApp.SocketIo.emit(SOCKET_TOPIC_WORKITEM, workitemStatus);
        res.status(204).end();
    } catch (err) {
        res.status(500).end("error");
    }
})

///////////////////////////////////////////////////////////////////////
/// Query the status of the workitem
///////////////////////////////////////////////////////////////////////
router.get('/da4revit/v1/revit/:workitem_id', async(req, res, next) => {
    const workitemId = req.params.workitem_id;
    try {
        const oauth = new OAuth(req.session);
        const oauth_client = oauth.get2LeggedClient();;
        const oauth_token = await oauth_client.authenticate();        
        let workitemRes = await getWorkitemStatus(workitemId, oauth_token.access_token);
        const body = workitemRes.body || {};
        if (body.reportUrl && body.status && body.status !== 'pending' && body.status !== 'inprogress') {
            try {
                const reportRes = await fetch(body.reportUrl);
                if (reportRes.ok) {
                    body.reportLog = await reportRes.text();
                }
            } catch (e) { }
        }
        res.status(200).end(JSON.stringify(body));
    } catch (err) {
        res.status(500).end("error");
    }
})


///////////////////////////////////////////////////////////////////////
///
///////////////////////////////////////////////////////////////////////
router.post('/callback/designautomation', async (req, res, next) => {
    // Best practice is to tell immediately that you got the call
    // so return the HTTP call and proceed with the business logic
    res.status(202).end();

    let workitemStatus = {
        'WorkitemId': req.body.id,
        'Status': "Success",
        'ExtraInfo' : null,
        'ReportLog' : null
    };
    if (req.body.reportUrl) {
        try {
            const reportRes = await fetch(req.body.reportUrl);
            if (reportRes.ok) {
                workitemStatus.ReportLog = await reportRes.text();
            }
        } catch (reportErr) {
            console.log('Failed to fetch Design Automation reportUrl:', reportErr);
        }
    }
    if (req.body.status === 'success') {
        const workitem = workitemList.find( (item) => {
            return item.workitemId === req.body.id;
        } )

        if( workitem === undefined ){
            console.log('The workitem: ' + req.body.id+ ' to callback is not in the item list')
            return;
        }
        let index = workitemList.indexOf(workitem);

        // publish the cloud model if it's changed
        if (workitem.cloudModelBody != null ) {
            workitemStatus.Status = 'Success';
            global.MyApp.SocketIo.emit(SOCKET_TOPIC_WORKITEM, workitemStatus);
            console.log("Publish the latest cloud model for the workitem:  " + workitem.workitemId);
            const itemId = workitem.cloudModelBody.data.relationships.resources.data[0].id;
            try{
                const commandApi = new CommandsApi();
                await commandApi.publishModel( workitem.projectId, workitem.cloudModelBody,{}, req.oauth_client, workitem.access_token_3Legged );
                // check if the revit cloud model is published successfully
                let retryTime = 3;
                while (retryTime-- > 0) {
                    await delay(5000);
                    const statusRes = await commandApi.getPublishModelJob(workitem.projectId, workitem.cloudModelBody, {}, req.oauth_client, workitem.access_token_3Legged);
                    if (statusRes.body.data && statusRes.body.data.attributes.status === "complete")
                        break;
                }
                console.log('Successfully published a new version of the file');
                workitemStatus.Status = 'Completed';
            }catch(err){
                console.log("Failed to publish the cloud model due to "+ err);
                workitemStatus.Status = 'Failed';
            }
        } else if( workitem.signedS3Info ) {
            // Call to complete the S3 upload the excel file.
            try{
                const objectApi = new ObjectsApi();
                const res = await objectApi.completeS3Upload(workitem.signedS3Info.BucketKey, workitem.signedS3Info.ObjectKey, { uploadKey: workitem.signedS3Info.UploadKey }, null, req.oauth_client, workitem.access_token_2Legged)
                const downloadInfo = await objectApi.getS3DownloadURL( res.body.bucketKey, res.body.objectKey, null, req.oauth_client, workitem.access_token_2Legged );
                workitemStatus.Status = 'Completed';
                // Download URL is only used internally by saveResultToSameCloudFolder; not sent to client.
                if ((workitem.dataFolderId || workitem.itemUrl) && workitem.access_token_3Legged) {
                    const nameMatch = workitemStatus.ReportLog && /Exporting file name is:\s*([^\r\n]+\.xlsx)/i.exec(workitemStatus.ReportLog);
                    const safeProjectName = (workitem.projectName || 'Project').replace(/%/g, 'pct').replace(/[\\/:*?"<>|]/g, '_').trim();
                    const outputFileName = nameMatch ? nameMatch[1].trim() : `GHD_PBI_DataFor_${safeProjectName}.xlsx`;
                    const cloudMsg = (workitem.dataFolderId && workitem.projectId) ? await saveResultToTargetFolder(workitem.projectId, workitem.dataFolderId, outputFileName, downloadInfo.body.url, req.oauth_client, workitem.access_token_3Legged) : await saveResultToSameCloudFolder(
                        workitem.itemUrl,
                        outputFileName,
                        downloadInfo.body.url,
                        req.oauth_client,
                        workitem.access_token_3Legged
                    );
                    workitemStatus.ReportLog = (workitemStatus.ReportLog ? workitemStatus.ReportLog + '\n' : '') + cloudMsg;
                }
            }catch(err){
                console.log("Failed to upload the output excel due to "+ err);
                workitemStatus.Status = 'Failed';
            }
        }else{
            workitemStatus.Status = 'Failed';
        }
        global.MyApp.SocketIo.emit(SOCKET_TOPIC_WORKITEM, workitemStatus);
        if (workitem.tempCloudFile && workitem.access_token_3Legged) {
            const cleanupMsg = await deleteCloudItem(workitem.tempCloudFile.projectId, workitem.tempCloudFile.itemId, workitem.tempCloudFile.fileName, workitem.access_token_3Legged);
            workitemStatus.ReportLog = (workitemStatus.ReportLog ? workitemStatus.ReportLog + '\n' : '') + cleanupMsg;
        }
        // Remove the workitem after it's done
        workitemList.splice(index, 1);
    }else{
        // Report if not successful.
        workitemStatus.Status = 'Failed';
        const failedIdx = workitemList.findIndex(item => item.workitemId === req.body.id);
        if (failedIdx >= 0) {
            const failedWi = workitemList[failedIdx];
            if (failedWi.tempCloudFile && failedWi.access_token_3Legged) {
                const cleanupMsg = await deleteCloudItem(failedWi.tempCloudFile.projectId, failedWi.tempCloudFile.itemId, failedWi.tempCloudFile.fileName, failedWi.access_token_3Legged);
                workitemStatus.ReportLog = (workitemStatus.ReportLog ? workitemStatus.ReportLog + '\n' : '') + cleanupMsg;
            }
            workitemList.splice(failedIdx, 1);
        }
        global.MyApp.SocketIo.emit(SOCKET_TOPIC_WORKITEM, workitemStatus);
        console.log(req.body);
    }
    return;
})


async function uploadBufferToSameCloudFolder(itemUrl, fileName, fileBuffer, oauthClient, token3Legged) {
    try {
        const parts = itemUrl.split('/');
        const itemsIdx = parts.lastIndexOf('items');
        if (itemsIdx < 1 || itemsIdx + 1 >= parts.length) {
            return { ok: false, message: 'Skipped ACC folder upload: invalid itemUrl.' };
        }
        const projectId = decodeURIComponent(parts[itemsIdx - 1]);
        const itemId = decodeURIComponent(parts[itemsIdx + 1]);
        const accessToken = token3Legged.access_token;
        const headers = {
            Authorization: 'Bearer ' + accessToken,
            'Content-Type': 'application/vnd.api+json'
        };

        const parentRes = await fetch(`https://developer.api.autodesk.com/data/v1/projects/${encodeURIComponent(projectId)}/items/${encodeURIComponent(itemId)}/parent`, { headers });
        if (!parentRes.ok) return { ok: false, message: `Failed to get parent folder (${parentRes.status}).` };
        const parentJson = await parentRes.json();
        const folderId = parentJson?.data?.id;
        if (!folderId) return { ok: false, message: 'Failed to resolve parent folderId.' };

        return await uploadBufferToFolder(projectId, folderId, fileName, fileBuffer, oauthClient, token3Legged);
    } catch (err) {
        console.log('uploadBufferToFolder error:', err);
        return { ok: false, message: `Error uploading to ACC/BIM360 folder: ${err.message || err}` };
    }
}

async function uploadBufferToFolder(projectId, folderId, fileName, fileBuffer, oauthClient, token3Legged) {
    try {
        const accessToken = token3Legged.access_token;
        const headers = {
            Authorization: 'Bearer ' + accessToken,
            'Content-Type': 'application/vnd.api+json'
        };
        const storageRes = await fetch(`https://developer.api.autodesk.com/data/v1/projects/${encodeURIComponent(projectId)}/storage`, {
            method: 'POST',
            headers,
            body: JSON.stringify({
                jsonapi: { version: '1.0' },
                data: {
                    type: 'objects',
                    attributes: { name: fileName },
                    relationships: {
                        target: { data: { type: 'folders', id: folderId } }
                    }
                }
            })
        });
        if (!storageRes.ok) return { ok: false, message: `Failed to create ACC storage (${storageRes.status}).` };
        const storageJson = await storageRes.json();
        const storageId = storageJson?.data?.id;
        const match = /^urn:adsk\.objects:os\.object:([^/]+)\/(.+)$/.exec(storageId || '');
        if (!match) return { ok: false, message: `Unexpected storage id: ${storageId}` };
        const [, bucketKey, objectKey] = match;

        const objectApi = new ObjectsApi();
        const s3UrlRes = await objectApi.getS3UploadURL(bucketKey, objectKey, null, oauthClient, token3Legged);
        const putRes = await fetch(s3UrlRes.body.urls[0], { method: 'PUT', body: fileBuffer });
        if (!putRes.ok) return { ok: false, message: `Failed to upload ${fileName} to S3 (${putRes.status}).` };
        await objectApi.completeS3Upload(bucketKey, objectKey, { uploadKey: s3UrlRes.body.uploadKey }, null, oauthClient, token3Legged);

        const contentsRes = await fetch(`https://developer.api.autodesk.com/data/v1/projects/${encodeURIComponent(projectId)}/folders/${encodeURIComponent(folderId)}/contents`, { headers });
        const contentsJson = contentsRes.ok ? await contentsRes.json() : { data: [] };
        const existingItem = (contentsJson.data || []).find(e => e.type === 'items' && e.attributes?.displayName === fileName);

        if (existingItem) {
            const verRes = await fetch(`https://developer.api.autodesk.com/data/v1/projects/${encodeURIComponent(projectId)}/versions`, {
                method: 'POST',
                headers,
                body: JSON.stringify({
                    jsonapi: { version: '1.0' },
                    data: {
                        type: 'versions',
                        attributes: { name: fileName, extension: { type: 'versions:autodesk.bim360:File', version: '1.0' } },
                        relationships: {
                            item: { data: { type: 'items', id: existingItem.id } },
                            storage: { data: { type: 'objects', id: storageId } }
                        }
                    }
                })
            });
            return {
                ok: verRes.ok,
                projectId,
                itemId: existingItem.id,
                message: verRes.ok ? `Uploaded new version of ${fileName} to ACC/BIM360 folder.` : `Failed to create version (${verRes.status}).`
            };
        } else {
            const itemCreateRes = await fetch(`https://developer.api.autodesk.com/data/v1/projects/${encodeURIComponent(projectId)}/items`, {
                method: 'POST',
                headers,
                body: JSON.stringify({
                    jsonapi: { version: '1.0' },
                    included: [{
                        type: 'versions',
                        id: '1',
                        attributes: { name: fileName, extension: { type: 'versions:autodesk.bim360:File', version: '1.0' } },
                        relationships: { storage: { data: { type: 'objects', id: storageId } } }
                    }],
                    data: {
                        type: 'items',
                        attributes: { displayName: fileName, extension: { type: 'items:autodesk.bim360:File', version: '1.0' } },
                        relationships: {
                            tip: { data: { type: 'versions', id: '1' } },
                            parent: { data: { type: 'folders', id: folderId } }
                        }
                    }
                })
            });
            const createdJson = itemCreateRes.ok ? await itemCreateRes.json() : null;
            return {
                ok: itemCreateRes.ok,
                projectId,
                itemId: createdJson?.data?.id || null,
                message: itemCreateRes.ok ? `Created ${fileName} in ACC/BIM360 folder.` : `Failed to create item (${itemCreateRes.status}).`
            };
        }
    } catch (err) {
        console.log('uploadBufferToFolder error:', err);
        return { ok: false, message: `Error uploading to ACC/BIM360 folder: ${err.message || err}` };
    }
}

async function saveResultToTargetFolder(projectId, folderId, fileName, downloadUrl, oauthClient, token3Legged) {
    const fileRes = await fetch(downloadUrl);
    if (!fileRes.ok) return `Failed to download result.xls (${fileRes.status}).`;
    const fileBuffer = Buffer.from(await fileRes.arrayBuffer());
    const result = await uploadBufferToFolder(projectId, folderId, fileName, fileBuffer, oauthClient, token3Legged);
    return result.message;
}

async function saveResultToSameCloudFolder(itemUrl, fileName, downloadUrl, oauthClient, token3Legged) {
    const fileRes = await fetch(downloadUrl);
    if (!fileRes.ok) return `Failed to download result.xls (${fileRes.status}).`;
    const fileBuffer = Buffer.from(await fileRes.arrayBuffer());
    const result = await uploadBufferToSameCloudFolder(itemUrl, fileName, fileBuffer, oauthClient, token3Legged);
    return result.message;
}

async function deleteCloudItem(projectId, itemId, fileName, token3Legged) {
    try {
        const res = await fetch(`https://developer.api.autodesk.com/data/v1/projects/${encodeURIComponent(projectId)}/versions`, {
            method: 'POST',
            headers: {
                Authorization: 'Bearer ' + token3Legged.access_token,
                'Content-Type': 'application/vnd.api+json'
            },
            body: JSON.stringify({
                jsonapi: { version: '1.0' },
                data: {
                    type: 'versions',
                    attributes: {
                        extension: { type: 'versions:autodesk.core:Deleted', version: '1.0' }
                    },
                    relationships: {
                        item: { data: { type: 'items', id: itemId } }
                    }
                }
            })
        });
        return res.ok
            ? `Removed temporary SharePoint file ${fileName} from ACC/BIM360 folder.`
            : `Failed to remove temporary SharePoint file ${fileName} (${res.status}).`;
    } catch (err) {
        console.log('deleteCloudItem error:', err);
        return `Error removing temporary SharePoint file ${fileName}: ${err.message || err}`;
    }
}

async function getContentFolderFiles(itemUrl, projectNumber, oauthClient, token3Legged) {
    try {
        const parts = itemUrl.split('/');
        const itemsIdx = parts.lastIndexOf('items');
        if (itemsIdx < 1 || itemsIdx + 1 >= parts.length) return [];

        const projectId = decodeURIComponent(parts[itemsIdx - 1]);
        const itemId = decodeURIComponent(parts[itemsIdx + 1]);
        const headers = { Authorization: 'Bearer ' + token3Legged.access_token };

        const parentRes = await fetch(`https://developer.api.autodesk.com/data/v1/projects/${encodeURIComponent(projectId)}/items/${encodeURIComponent(itemId)}/parent`, { headers });
        if (!parentRes.ok) {
            console.log(`Content lookup: failed to get parent folder (${parentRes.status})`);
            return [];
        }
        const folderId = (await parentRes.json())?.data?.id;
        if (!folderId) return [];

        const parentContentsRes = await fetch(`https://developer.api.autodesk.com/data/v1/projects/${encodeURIComponent(projectId)}/folders/${encodeURIComponent(folderId)}/contents`, { headers });
        if (!parentContentsRes.ok) return [];
        const parentContents = (await parentContentsRes.json())?.data || [];

        const contentFolder = parentContents.find(
            e => e.type === 'folders' && e.attributes?.displayName?.toLowerCase() === 'content'
        );
        if (!contentFolder) {
            console.log('Content subfolder not found next to the .rvt file.');
            return [];
        }

        const contentRes = await fetch(`https://developer.api.autodesk.com/data/v1/projects/${encodeURIComponent(projectId)}/folders/${encodeURIComponent(contentFolder.id)}/contents`, { headers });
        if (!contentRes.ok) return [];
        const contentItems = (await contentRes.json())?.data || [];

        const excelItems = contentItems.filter(e => {
            if (e.type !== 'items') return false;
            const name = (e.attributes?.displayName || '').toUpperCase();
            if (!name.endsWith('.XLSX') && !name.endsWith('.XLS')) return false;
            const isTemplateSource = name.includes('GHD_TEMPLATE_SOURCE');
            const hasUnit = name.includes('MET') || name.includes('IMP');
            const isProj = name.includes('_PROJ_');
            const matchesProj = !isProj || !projectNumber || name.includes(projectNumber.toUpperCase());
            return isTemplateSource && hasUnit && matchesProj;
        });

        const objectApi = new ObjectsApi();
        const results = [];
        for (const item of excelItems) {
            const tipRes = await fetch(`https://developer.api.autodesk.com/data/v1/projects/${encodeURIComponent(projectId)}/items/${encodeURIComponent(item.id)}/tip`, { headers });
            if (!tipRes.ok) continue;
            const storageId = (await tipRes.json())?.data?.relationships?.storage?.data?.id;
            const match = /^urn:adsk\.objects:os\.object:([^/]+)\/(.+)$/.exec(storageId || '');
            if (!match) continue;
            const [, bucketKey, objectKey] = match;
            const dlRes = await objectApi.getS3DownloadURL(bucketKey, objectKey, { minutesExpiration: 60 }, oauthClient, token3Legged);
            results.push({
                fileName: item.attributes.displayName,
                url: dlRes.body.url
            });
        }
        return results;
    } catch (err) {
        console.log('getContentFolderFiles error:', err);
        return [];
    }
}

///////////////////////////////////////////////////////////////////////
/// Hub-wide project discovery for batch ModelHealth extraction
///////////////////////////////////////////////////////////////////////
router.get('/da4revit/v1/hub/projects', async (req, res) => {
    const hubId = (req.query.hubId || '').trim();
    const logKey = (req.query.logKey || '').trim();
    const emitDiscoveryLog = (line) => {
        console.log(line);
        if (logKey && global.MyApp && global.MyApp.SocketIo) {
            global.MyApp.SocketIo.emit('Workitem-Log', { logKey, line });
        }
    };
    if (!hubId) {
        return res.status(400).json({ error: 'Missing hubId parameter.' });
    }
    try {
        const headers = { Authorization: 'Bearer ' + req.oauth_token.access_token };
        const rawProjects = [];
        let nextUrl = `https://developer.api.autodesk.com/project/v1/hubs/${encodeURIComponent(hubId)}/projects`;
        while (nextUrl) {
            const projRes = await fetch(nextUrl, { headers });
            if (!projRes.ok) {
                return res.status(projRes.status).json({ error: `Failed to list hub projects (${projRes.status}).` });
            }
            const projJson = await projRes.json();
            if (Array.isArray(projJson.data)) rawProjects.push(...projJson.data);
            nextUrl = projJson?.links?.next?.href || null;
        }

        const projects = new Array(rawProjects.length);
        const DISCOVERY_CONCURRENCY = Math.min(5, Math.max(1, rawProjects.length));
        let nextProjIdx = 0;

        async function runDiscoveryWorker() {
            while (true) {
                const idx = nextProjIdx++;
                if (idx >= rawProjects.length) break;
                projects[idx] = await inspectProjectForHub(
                    hubId,
                    rawProjects[idx],
                    idx,
                    rawProjects.length,
                    headers,
                    req.oauth_client,
                    req.oauth_token,
                    emitDiscoveryLog
                );
            }
        }

        await Promise.all(Array.from({ length: DISCOVERY_CONCURRENCY }, () => runDiscoveryWorker()));

        res.json({ hubId, projects });
    } catch (err) {
        console.error('hub/projects error:', err);
        res.status(500).json({ error: err?.message || String(err) });
    }
});

///////////////////////////////////////////////////////////////////////
/// Run batch extraction WorkItem for a single project (multiple .rvt models -> 1 Excel)
///////////////////////////////////////////////////////////////////////
router.post('/da4revit/v1/revit/project-excel', async (req, res) => {
    const { projectId, projectName, projectNumber, dataFolderId, contentFiles, models } = req.body || {};
    if (!projectId || !dataFolderId || !Array.isArray(models) || models.length === 0) {
        return res.status(400).json({ error: 'Missing projectId, dataFolderId, or models.' });
    }

    const oauth = new OAuth(req.session);
    const oauth_client = oauth.get2LeggedClient();
    const oauth_token = await oauth_client.authenticate();

    const bucketKey = credentials.client_id.toLowerCase() + '_designautomation';
    try {
        await new BucketsApi().createBucket({ bucketKey, policyKey: 'transient' }, {}, oauth_client, oauth_token);
    } catch (err) { }

    try {
        const objectApi = new ObjectsApi();
        // logKey initialized above
        const logKey = Date.now().toString(36) + Math.random().toString(36).slice(2, 8);
        const tempOutputKey = `RevitParams_${logKey}.xls`;
        const response = await objectApi.getS3UploadURL(bucketKey, tempOutputKey, { minutesExpiration: 60 }, oauth_client, oauth_token);
        const signedS3Info = {
            BucketKey: bucketKey,
            ObjectKey: tempOutputKey,
            UploadKey: response.body.uploadKey
        };

        // logKey initialized above
        const inputJson = {
            Export: true,
            IncludeFireRating: true,
            IncludeComments: true,
            Region: 'CAN',
            projectId,
            projectName: projectName || projectNumber || projectId,
            projectNumber: projectNumber || '',
            dataFolderId,
            contentFiles: Array.isArray(contentFiles) ? contentFiles : [],
            models: models.map(m => ({
                fileName: m.fileName,
                projectGuid: m.projectGuid,
                modelGuid: m.modelGuid
            }))
        };
        if (designAutomation.webhook_url) {
            try {
                inputJson.logUrl = new URL('/api/aps/da4revit/v1/log', designAutomation.webhook_url).toString();
                inputJson.logKey = logKey;
            } catch (e) { }
        }

        const paramsKey = `params_${logKey}.json`;
        const paramsUploadRes = await objectApi.getS3UploadURL(bucketKey, paramsKey, { minutesExpiration: 60 }, oauth_client, oauth_token);
        await fetch(paramsUploadRes.body.urls[0], { method: 'PUT', body: JSON.stringify(inputJson) });
        await objectApi.completeS3Upload(bucketKey, paramsKey, { uploadKey: paramsUploadRes.body.uploadKey }, null, oauth_client, oauth_token);
        const paramsDownloadRes = await objectApi.getS3DownloadURL(bucketKey, paramsKey, { minutesExpiration: 60 }, oauth_client, oauth_token);
        inputJson._paramsFileUrl = paramsDownloadRes.body.url;

        const result = await exportExcel(inputJson, response.body.urls[0], signedS3Info, req.oauth_token, oauth_token);
        if (result === null || result.statusCode !== 200) {
            return res.status(500).json({ error: 'Failed to submit project WorkItem.' });
        }

        res.status(200).json({
            workItemId: result.body.id,
            workItemStatus: result.body.status,
            logKey,
            contentFiles: (inputJson.contentFiles || []).map(f => f.fileName),
            modelCount: inputJson.models.length
        });
    } catch (err) {
        console.error('project-excel error:', err);
        res.status(500).json({ error: err?.message || err?.statusMessage || String(err) });
    }
});

async function getFolderContentsList(projectId, folderId, headers) {
    const items = [];
    let nextUrl = `https://developer.api.autodesk.com/data/v1/projects/${encodeURIComponent(projectId)}/folders/${encodeURIComponent(folderId)}/contents`;
    while (nextUrl) {
        const res = await fetch(nextUrl, { headers });
        if (!res.ok) break;
        const json = await res.json();
        if (Array.isArray(json.data)) items.push(...json.data);
        nextUrl = json?.links?.next?.href || null;
    }
    return items;
}

async function findSubfolderByPath(projectId, rootFolderId, segments, headers) {
    let current = { id: rootFolderId };
    for (const seg of segments) {
        const candidates = (Array.isArray(seg) ? seg : [seg]).map(s => s.toLowerCase());
        const children = await getFolderContentsList(projectId, current.id, headers);
        const match = children.find(
            e => e.type === 'folders' && candidates.includes((e.attributes?.displayName || e.attributes?.name || '').trim().toLowerCase())
        );
        if (!match) return null;
        current = match;
    }
    return current;
}

async function inspectProjectForHub(hubId, proj, idx, total, headers, oauthClient, oauthToken, emitDiscoveryLog) {
    const projectId = proj.id;
    const projectName = proj.attributes?.name || projectId;
    emitDiscoveryLog(`Analyzing project [${idx + 1}/${total}]: ${projectName}`);
    const projMatch = /^([^\s-]+)/.exec(projectName.trim());
    const projectNumber = projMatch ? projMatch[1] : projectName.trim();

    const entry = {
        projectId,
        projectName,
        projectNumber,
        dataFolderId: null,
        contentFiles: [],
        models: [],
        skipReason: null
    };

    try {
        const topRes = await fetch(`https://developer.api.autodesk.com/project/v1/hubs/${encodeURIComponent(hubId)}/projects/${encodeURIComponent(projectId)}/topFolders`, { headers });
        if (!topRes.ok) {
            entry.skipReason = `Cannot access top folders (${topRes.status})`;
            return entry;
        }
        const topFolders = (await topRes.json())?.data || [];
        const projectFilesFolder =
            topFolders.find(f => ['project files', 'archivos de proyecto'].includes((f.attributes?.displayName || f.attributes?.name || '').trim().toLowerCase())) ||
            topFolders[0];
        if (!projectFilesFolder) {
            entry.skipReason = 'Project Files folder not found';
            return entry;
        }

        const modelHealthFolder = await findSubfolderByPath(projectId, projectFilesFolder.id, [['00 Standards', '00-Standards', 'Standards'], 'ModelHealth'], headers);
        if (!modelHealthFolder) {
            entry.skipReason = 'Project Files/(00 Standards | 00-Standards)/ModelHealth folder not found';
            return entry;
        }

        const [contentFolder, dataFolder] = await Promise.all([
            findSubfolderByPath(projectId, modelHealthFolder.id, ['Content'], headers),
            findSubfolderByPath(projectId, modelHealthFolder.id, ['Data'], headers)
        ]);
        if (!contentFolder) {
            entry.skipReason = 'Project Files/Standards/ModelHealth/Content folder not found';
            return entry;
        }
        if (!dataFolder) {
            entry.skipReason = 'Project Files/Standards/ModelHealth/Data folder not found';
            return entry;
        }
        entry.dataFolderId = dataFolder.id;

        const [contentFiles, targetFolders] = await Promise.all([
            fetchContentExcelFilesFromFolder(projectId, contentFolder.id, projectNumber, oauthClient, oauthToken),
            findDesignOrWipFolders(projectId, projectFilesFolder.id, headers)
        ]);
        entry.contentFiles = contentFiles;

        if (targetFolders.length === 0) {
            entry.skipReason = 'Neither "01 Design" nor "WIP" folder found under Project Files';
            return entry;
        }

        const folderModelsList = await Promise.all(
            targetFolders.map(tf => collectRvtModelsRecursively(projectId, tf.id, headers))
        );
        const seenModelIds = new Set();
        for (const foundModels of folderModelsList) {
            for (const m of foundModels) {
                if (!seenModelIds.has(m.itemId)) {
                    seenModelIds.add(m.itemId);
                    entry.models.push(m);
                }
            }
        }

        if (entry.models.length === 0) {
            entry.skipReason = 'No Revit Cloud Models (.rvt) found in 01 Design / WIP';
        }
    } catch (projErr) {
        entry.skipReason = `Error inspecting project: ${projErr.message || projErr}`;
    }
    return entry;
}

async function findDesignOrWipFolders(projectId, projectFilesFolderId, headers) {
    const matches = [];
    const queue = [projectFilesFolderId];
    let depth = 0;
    while (queue.length > 0 && depth < 3) {
        const nextQueue = [];
        const levelContents = await Promise.all(
            queue.map(fid => getFolderContentsList(projectId, fid, headers))
        );
        for (const children of levelContents) {
            for (const child of children) {
                if (child.type !== 'folders') continue;
                const name = (child.attributes?.displayName || child.attributes?.name || '').trim().toLowerCase();
                if (name === '01 design' || name.includes('wip')) {
                    matches.push(child);
                } else if (name !== '00 standards' && name !== '00-standards' && name !== 'standards') {
                    nextQueue.push(child.id);
                }
            }
        }
        if (matches.length > 0) break;
        queue.length = 0;
        queue.push(...nextQueue);
        depth++;
    }
    return matches;
}

async function collectRvtModelsRecursively(projectId, folderId, headers) {
    const contents = await getFolderContentsList(projectId, folderId, headers);
    const subfolders = contents.filter(e => e.type === 'folders');
    const rvtItems = contents.filter(e => {
        if (e.type !== 'items') return false;
        const name = e.attributes?.displayName || e.attributes?.name || '';
        return name.toLowerCase().endsWith('.rvt');
    });

    const [subResults, itemResults] = await Promise.all([
        Promise.all(subfolders.map(sf => collectRvtModelsRecursively(projectId, sf.id, headers))),
        Promise.all(rvtItems.map(async (entry) => {
            const name = entry.attributes?.displayName || entry.attributes?.name || '';
            const tipRes = await fetch(`https://developer.api.autodesk.com/data/v1/projects/${encodeURIComponent(projectId)}/items/${encodeURIComponent(entry.id)}/tip`, { headers });
            if (!tipRes.ok) return null;
            const tipData = (await tipRes.json())?.data;
            const extData = tipData?.attributes?.extension?.data;
            if (extData?.projectGuid && extData?.modelGuid) {
                return {
                    itemId: entry.id,
                    fileName: name,
                    projectGuid: extData.projectGuid,
                    modelGuid: extData.modelGuid
                };
            }
            return null;
        }))
    ]);

    const models = [];
    for (const sub of subResults) models.push(...sub);
    for (const item of itemResults) {
        if (item) models.push(item);
    }
    return models;
}

async function fetchContentExcelFilesFromFolder(projectId, contentFolderId, projectNumber, oauthClient, token3Legged) {
    const headers = { Authorization: 'Bearer ' + token3Legged.access_token };
    const contentItems = await getFolderContentsList(projectId, contentFolderId, headers);
    const excelItems = contentItems.filter(e => {
        if (e.type !== 'items') return false;
        const name = (e.attributes?.displayName || '').toUpperCase();
        if (!name.endsWith('.XLSX') && !name.endsWith('.XLS')) return false;
        const isTemplateSource = name.includes('GHD_TEMPLATE_SOURCE');
        const hasUnit = name.includes('MET') || name.includes('IMP');
        const isProj = name.includes('_PROJ_');
        const matchesProj = !isProj || !projectNumber || name.includes(projectNumber.toUpperCase());
        return isTemplateSource && hasUnit && matchesProj;
    });

    const objectApi = new ObjectsApi();
    const resolved = await Promise.all(excelItems.map(async (item) => {
        const tipRes = await fetch(`https://developer.api.autodesk.com/data/v1/projects/${encodeURIComponent(projectId)}/items/${encodeURIComponent(item.id)}/tip`, { headers });
        if (!tipRes.ok) return null;
        const storageId = (await tipRes.json())?.data?.relationships?.storage?.data?.id;
        const match = /^urn:adsk\.objects:os\.object:([^/]+)\/(.+)$/.exec(storageId || '');
        if (!match) return null;
        const [, bucketKey, objectKey] = match;
        const dlRes = await objectApi.getS3DownloadURL(bucketKey, objectKey, { minutesExpiration: 60 }, oauthClient, token3Legged);
        return {
            fileName: item.attributes.displayName,
            url: dlRes.body.url
        };
    }));
    return resolved.filter(Boolean);
}

module.exports = router;
