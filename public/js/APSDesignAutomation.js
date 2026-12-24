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

$(document).ready(function () {

    $('input:radio[name="exportOrImport"]').click(function () {
        var checkValue = $('input:radio[name="exportOrImport"]:checked').val();
        if (checkValue === 'import') {
            $('#importSharedParameters').show();

        } else {
            $('#importSharedParameters').hide();
        }
    });

    $('#startWorkitem').click(startWorkitem);
    $('#cancelBtn').click(async function () {
        if (workingItem != null) {
            try {
                await cancelWorkitem(workingItem);
                console.log('The job is cancelled');
            } catch (err) {
                console.log('Failed to cancel the job');
            }
        }
    });


    $('#inputFile').change(function () {
        _fileInputForm = this;
        if (_fileInputForm.files.length === 0)
            return;

        var file = _fileInputForm.files[0];

        const fileNameParams = file.name.split('.');
        if (fileNameParams[fileNameParams.length - 1].toLowerCase() !== "xls") {
            alert('please select Excel file and try again');
            _fileInputForm.value = '';
            return;
        }
    });
});

var sourceNode = null;
var workingItem = null;
var pollTimer = null;
var lastPolledStatus = null;
var activeLogKey = null;
var inputExcel = null;
var exporting = true;
var _fileInputForm = null;


const SOCKET_TOPIC_WORKITEM = 'Workitem-Notification';
// const BUCKET_KEY = 'revitiosamplebyzhong';

socketio = io();
socketio.on('Workitem-Log', (data) => {
  if (!data || !data.line) return;
  if (!activeLogKey || !data.logKey || data.logKey === activeLogKey) {
    appendDaLog('[LIVE] ' + data.line);
  }
});
socketio.on(SOCKET_TOPIC_WORKITEM, (data) => {
    if (workingItem === null || data.WorkitemId !== workingItem)
        return;

    const status = data.Status.toLowerCase();
    appendDaLog('WorkItem status: ' + data.Status);
    if (data.ReportLog) {
        appendDaLog('--- Design Automation Report ---\n' + data.ReportLog);
    }
    updateStatus(status, data.ExtraInfo);

    // enable the create button and refresh the hubs when completed/failed/cancelled
    if (status === 'completed' || status === 'failed' || status === 'cancelled') {
        console.log('Workitem finished:', data);
        stopWorkitemPolling();
        activeLogKey = null;
        workingItem = null;
    }
    if (status === 'completed' && sourceNode != null) {
        console.log('Parameters are handled');
        console.log(data);
        if (!exporting) {
            let instance = $('#sourceHubs').jstree(true);
            parentNode = instance.get_parent(sourceNode);
            instance.refresh_node(parentNode);
        }
        sourceNode = null;
    }
})




async function startWorkitem() {
    const instanceTree = $('#sourceHubs').jstree(true);
    if (instanceTree == null) {
        alert('Can not get the user hub');
        return;
    }

    sourceNode = instanceTree.get_selected(true)[0];
    // use == here because sourceNode may be undefined or null
    if (sourceNode == null || sourceNode.type !== 'versions') {
        alert('Can not get the selected file, please make sure you select a version as input');
        return;
    }

    const fileName = instanceTree.get_text(sourceNode.parent);
    const fileNameParams = fileName.split('.');
    if (fileNameParams[fileNameParams.length - 1].toLowerCase() !== "rvt") {
        alert('please select Revit project and try again');
        return;
    }

    if (sourceNode.original.revitCloudId == null) {
        alert('Can not get the revit cloud guid from the version');
        return;
    }

    exporting = true;
    const includeFireRating = true;
    const includeComments = true;

    if (!includeFireRating && !includeComments) {
        alert('Please at least select one parameter you want to Export|Import');
        return;
    }

    const cloudParams = sourceNode.original.revitCloudId.split('|');
    const inputJson = {
        Export: exporting,
        IncludeFireRating: includeFireRating,
        IncludeComments: includeComments,
        Region: "CAN",
        ProjectGuid: cloudParams[0],
        ModelGuid: cloudParams[1]
    };

    try {
        let res = null;
        if (exporting) {
            $('#daLogPanel').text('');
            appendDaLog('Starting WorkItem for: ' + fileName);
            updateStatus('started');
            const projectNode = (sourceNode.parents || []).map(id => instanceTree.get_node(id)).find(n => n && (n.type === 'bim360projects' || n.type === 'a360projects' || n.type === 'projects'));
            const projectName = projectNode ? projectNode.text : fileName.replace(/\.rvt$/i, '');
            res = await exportExcel({ ...inputJson, itemUrl: sourceNode.parent, projectName });
            activeLogKey = res.logKey || null;
            console.log('The parameters are exported');
            appendDaLog('WorkItem submitted: ' + res.workItemId + ' (' + res.workItemStatus + ')');
            if (res.contentFiles && res.contentFiles.length > 0) {
                appendDaLog('Content folder files found: ' + res.contentFiles.join(', '));
            } else {
                appendDaLog('No matching MET/IMP Excel files found in Content folder.');
            }
        }
        else {
            if (_fileInputForm == null || _fileInputForm.files.length === 0) {
                alert('Please select input Excel first');
                return;
            }
            $('#daLogPanel').text('');
            appendDaLog('Starting WorkItem for: ' + fileName);
            updateStatus('started');
            var file = _fileInputForm.files[0];
            const storageUrl = await uploadExcel(file);
            console.log(storageUrl);
            res = await importExcel(storageUrl, inputJson, sourceNode.parent, fileName);
            console.log('The parameters are imported');
        }
        console.log(res);
        workingItem = res.workItemId;
        updateStatus(res.workItemStatus);
        startWorkitemPolling(workingItem);
    } catch (err) {
        console.log('Failed to handle the parameters', err?.status, err?.responseText || err);
        appendDaLog('ERROR: ' + (err?.responseText || err?.statusText || JSON.stringify(err)));
        updateStatus('failed');
    }

    return;
}

async function uploadExcel(file) {
    let def = $.Deferred();

    if (file === null) {
        def.reject('input file is null');
        return def.promise();
    }

    var formData = new FormData();
    formData.append('fileToUpload', file);

    $.ajax({
        url: '/api/aps/datamanagement/v1/oss/object',
        data: formData,
        processData: false,
        contentType: false,
        type: 'POST',
        success: function (data) {
            inputExcel = data;
            console.log(data);
            def.resolve(data);
        },
        error: function (err) {
            def.reject(err);
        }

    });
    return def.promise();
}



async function exportExcel(inputJson) {
    let def = $.Deferred();

    jQuery.get({
        url: '/api/aps/da4revit/v1/revit/excel',
        contentType: 'application/json', // The data type was sent
        dataType: 'json', // The data type will be received
        data: inputJson,
        success: function (res) {
            def.resolve(res);
        },
        error: function (err) {
            def.reject(err);
        }
    });

    return def.promise();
}


async function importExcel(inputExcel, inputJson, itemId, fileName) {
    let def = $.Deferred();

    jQuery.post({
        url: '/api/aps/da4revit/v1/revit/excel',
        contentType: 'application/json', // The data type was sent
        dataType: 'json', // The data type will be received
        data: JSON.stringify({
            'InputExcUrl': inputExcel,
            'ItemUrl': itemId,
            'FileItemName': fileName,
            'Data': inputJson
        }),

        success: function (res) {
            def.resolve(res);
        },
        error: function (err) {
            def.reject(err);
        }
    });

    return def.promise();

}




function cancelWorkitem(workitemId) {
    let def = $.Deferred();

    if (workitemId === null || workitemId === '') {
        def.reject("parameters are not correct.");
        return def.promise();
    }

    $.ajax({
        url: '/api/aps/da4revit/v1/revit/' + encodeURIComponent(workitemId),
        type: "delete",
        dataType: "json",
        success: function (res) {
            def.resolve(res);
        },
        error: function (err) {
            def.reject(err);
        }
    });
    return def.promise();
}


function getWorkitemStatus(workitemId) {
    let def = $.Deferred();

    if (workitemId === null || workitemId === '') {
        def.reject("parameters are not correct.");
        return def.promise();
    }

    jQuery.get({
        url: '/api/aps/da4revit/v1/revit/' + encodeURIComponent(workitemId),
        dataType: 'json',
        success: function (res) {
            def.resolve(res);
        },
        error: function (err) {
            console.log(err)
            def.reject(err);
        }
    });
    return def.promise();
}


function stopWorkitemPolling() {
    if (pollTimer) {
        clearInterval(pollTimer);
        pollTimer = null;
    }
    lastPolledStatus = null;
}

function startWorkitemPolling(workitemId) {
    stopWorkitemPolling();
    const pollStartTime = Date.now();
    let lastHeartbeatAt = pollStartTime;
    pollTimer = setInterval(async function () {
        if (!workingItem || workingItem !== workitemId) {
            stopWorkitemPolling();
        activeLogKey = null;
            return;
        }
        try {
            const res = await $.getJSON('/api/aps/da4revit/v1/revit/' + encodeURIComponent(workitemId));
            const st = (res.status || '').toLowerCase();
            if (st && st !== lastPolledStatus) {
                lastPolledStatus = st;
                lastHeartbeatAt = Date.now();
                appendDaLog('Polled APS status: ' + res.status);
            } else if ((st === 'pending' || st === 'inprogress') && Date.now() - lastHeartbeatAt >= 30000) {
                lastHeartbeatAt = Date.now();
                const secs = Math.floor((lastHeartbeatAt - pollStartTime) / 1000);
                const mins = Math.floor(secs / 60);
                const rem = secs % 60;
                appendDaLog(`Still running (${res.status})... ${mins}m ${rem}s elapsed`);
            }
            if (st && st !== 'pending' && st !== 'inprogress') {
                // Terminal status reached; give webhook a moment, otherwise surface report directly
                stopWorkitemPolling();
        activeLogKey = null;
                setTimeout(function () {
                    if (workingItem === workitemId) {
                        if (res.reportLog) {
                            appendDaLog('--- Design Automation Report (via polling) ---\n' + res.reportLog);
                        }
                        workingItem = null;
                        updateStatus(st === 'success' ? 'completed' : (st === 'cancelled' ? 'cancelled' : 'failed'));
                    }
                }, 4000);
            }
        } catch (err) {
            console.log('Polling error:', err);
        }
    }, 10000);
}

function appendDaLog(message) {
    const panel = $('#daLogPanel');
    if (!panel.length) return;
    const ts = new Date().toLocaleTimeString();
    const existing = panel.text();
    panel.text((existing ? existing + '\n' : '') + '[' + ts + '] ' + message);
    panel.scrollTop(panel[0].scrollHeight);
}

function updateStatus(status, extraInfo = '') {
    let statusText = document.getElementById('statusText');
    let upgradeBtnElm = document.getElementById('startWorkitem');
    let cancelBtnElm = document.getElementById('cancelBtn');
    switch (status) {
        case "started":
            setProgress(20, 'parametersUpdateProgressBar');
            statusText.innerHTML = "<h4>Step " + (exporting ? "1/3" : "1/4") + ":  Uploading input parameters</h4>"
            // Disable Create and Cancel button
            upgradeBtnElm.disabled = true;
            cancelBtnElm.disabled = true;
            break;
        case "pending":
            setProgress(40, 'parametersUpdateProgressBar');
            statusText.innerHTML = "<h4>Step " + (exporting ? "2/3" : "2/4") + ": Running Design Automation</h4>"
            upgradeBtnElm.disabled = true;
            cancelBtnElm.disabled = false;
            break;
        case "success":
            setProgress(80, 'parametersUpdateProgressBar');
            statusText.innerHTML = "<h4>Step 3/4: Publishing the latest Revit Cloud Model</h4>"
            upgradeBtnElm.disabled = true;
            cancelBtnElm.disabled = true;
            break;
        case "completed":
            setProgress(100, 'parametersUpdateProgressBar');
            statusText.innerHTML = "<h4>Step 3/3: Done, Check in Autodesk Docs</h4>";
            // Enable Create and Cancel button
            upgradeBtnElm.disabled = false;
            cancelBtnElm.disabled = true;
            break;
        case "failed":
            setProgress(0, 'parametersUpdateProgressBar');
            statusText.innerHTML = "<h4>Failed to process Excel</h4>"
            // Enable Create and Cancel button
            upgradeBtnElm.disabled = false;
            cancelBtnElm.disabled = true;
            break;
        case "cancelled":
            setProgress(0, 'parametersUpdateProgressBar');
            statusText.innerHTML = "<h4>The operation is cancelled</h4>"
            // Enable Create and Cancel button
            upgradeBtnElm.disabled = false;
            cancelBtnElm.disabled = true;
            break;
    }
}


function setProgress(percent, progressbarId) {
    let progressBar = document.getElementById(progressbarId);
    progressBar.style = "width: " + percent + "%;";
    if (percent === 100) {
        progressBar.parentElement.className = "progress progress-striped"
    } else {
        progressBar.parentElement.className = "progress progress-striped active"
    }
}
