const path = require('path');

function isSharePointConfigured() {
    return Boolean(
        process.env.MS_TENANT_ID &&
        process.env.MS_CLIENT_ID &&
        process.env.MS_CLIENT_SECRET &&
        (process.env.SHAREPOINT_FOLDER_URL ||
            process.env.MS_SHAREPOINT_URL ||
            process.env.SHAREPOINT_FILE_URL ||
            (process.env.SHAREPOINT_SITE_HOST &&
                process.env.SHAREPOINT_SITE_PATH &&
                (process.env.SHAREPOINT_FOLDER_PATH || process.env.SHAREPOINT_FILE_PATH)))
    );
}

async function getGraphAccessToken() {
    const tenantId = process.env.MS_TENANT_ID;
    const clientId = process.env.MS_CLIENT_ID;
    const clientSecret = process.env.MS_CLIENT_SECRET;

    const tokenUrl = `https://login.microsoftonline.com/${encodeURIComponent(tenantId)}/oauth2/v2.0/token`;
    const body = new URLSearchParams({
        client_id: clientId,
        client_secret: clientSecret,
        scope: 'https://graph.microsoft.com/.default',
        grant_type: 'client_credentials'
    });

    const res = await fetch(tokenUrl, {
        method: 'POST',
        headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
        body
    });

    if (!res.ok) {
        throw new Error(`Microsoft Graph token error (${res.status}): ${await res.text()}`);
    }

    const json = await res.json();
    return json.access_token;
}

function toSharingToken(sharingUrl) {
    const base64 = Buffer.from(sharingUrl, 'utf8')
        .toString('base64')
        .replace(/=+$/, '')
        .replace(/\//g, '_')
        .replace(/\+/g, '-');
    return `u!${base64}`;
}

async function resolveDriveId(siteId, driveName, authHeaders) {
    if (!driveName) return null;
    const drivesRes = await fetch(`https://graph.microsoft.com/v1.0/sites/${siteId}/drives`, { headers: authHeaders });
    if (!drivesRes.ok) {
        throw new Error(`SharePoint drives lookup failed (${drivesRes.status}): ${await drivesRes.text()}`);
    }
    const drivesJson = await drivesRes.json();
    const matched = (drivesJson.data || drivesJson.value || []).find(
        d => d.name && d.name.toLowerCase() === driveName.toLowerCase()
    );
    if (!matched) {
        throw new Error(`SharePoint drive '${driveName}' not found on site.`);
    }
    return matched.id;
}

function matchesFilter(fileName, projectNumber) {
    const upper = fileName.toUpperCase();
    const isExcel = upper.endsWith('.XLSX') || upper.endsWith('.XLS');
    if (!isExcel) return false;
    const hasUnit = upper.includes('MET') || upper.includes('IMP');
    const hasProj = !projectNumber || upper.includes(projectNumber.toUpperCase());
    return hasUnit && hasProj;
}

async function downloadGraphDriveItem(item, authHeaders) {
    const downloadUrl = item['@microsoft.graph.downloadUrl'];
    const res = downloadUrl
        ? await fetch(downloadUrl)
        : await fetch(`https://graph.microsoft.com/v1.0/drives/${item.parentReference.driveId}/items/${item.id}/content`, { headers: authHeaders });

    if (!res.ok) {
        throw new Error(`SharePoint file download failed for '${item.name}' (${res.status}): ${await res.text()}`);
    }
    return {
        fileName: item.name,
        buffer: Buffer.from(await res.arrayBuffer())
    };
}

async function downloadSharePointFolderFiles(projectNumber) {
    if (!isSharePointConfigured()) {
        return [];
    }

    const accessToken = await getGraphAccessToken();
    const authHeaders = { Authorization: `Bearer ${accessToken}` };

    // Single-file fallback if SHAREPOINT_FILE_URL or SHAREPOINT_FILE_PATH is used
    if (process.env.SHAREPOINT_FILE_URL) {
        const shareId = toSharingToken(process.env.SHAREPOINT_FILE_URL.trim());
        const metaRes = await fetch(`https://graph.microsoft.com/v1.0/shares/${shareId}/driveItem`, { headers: authHeaders });
        if (!metaRes.ok) throw new Error(`SharePoint share metadata failed (${metaRes.status}): ${await metaRes.text()}`);
        const meta = await metaRes.json();
        const contentRes = await fetch(`https://graph.microsoft.com/v1.0/shares/${shareId}/driveItem/content`, { headers: authHeaders });
        if (!contentRes.ok) throw new Error(`SharePoint share download failed (${contentRes.status}): ${await contentRes.text()}`);
        return [{ fileName: meta.name || 'sharepoint_file.xlsx', buffer: Buffer.from(await contentRes.arrayBuffer()) }];
    }

    let childrenUrl;
    const folderUrl = (process.env.SHAREPOINT_FOLDER_URL || process.env.MS_SHAREPOINT_URL || '').trim();
    if (folderUrl) {
        const parsed = new URL(folderUrl);
        const idParam = parsed.searchParams.get('id');
        const targetPath = (idParam && /^\/sites\/[^/]+\/[^/]+/i.test(idParam))
            ? idParam
            : ((/^\/sites\/[^/]+\/[^/]+/i.test(parsed.pathname) && !parsed.pathname.includes('/Forms/'))
                ? decodeURIComponent(parsed.pathname)
                : null);
        if (targetPath) {
            const segs = targetPath.replace(/^\/+/, '').split('/');
            const sitePath = `/${segs[0]}/${segs[1]}`;
            const driveName = segs[2];
            const folderPath = segs.slice(3).join('/');

            const siteRes = await fetch(`https://graph.microsoft.com/v1.0/sites/${encodeURIComponent(parsed.hostname)}:${sitePath}`, { headers: authHeaders });
            if (!siteRes.ok) throw new Error(`SharePoint site lookup failed (${siteRes.status}): ${await siteRes.text()}`);
            const site = await siteRes.json();

            const driveId = await resolveDriveId(site.id, driveName, authHeaders);
            const encodedPath = folderPath.split('/').map(encodeURIComponent).join('/');
            childrenUrl = driveId
                ? `https://graph.microsoft.com/v1.0/drives/${driveId}/root:/${encodedPath}:/children`
                : `https://graph.microsoft.com/v1.0/sites/${site.id}/drive/root:/${encodedPath}:/children`;
        } else {
            const shareId = toSharingToken(folderUrl);
            childrenUrl = `https://graph.microsoft.com/v1.0/shares/${shareId}/driveItem/children`;
        }
    } else {
        const host = process.env.SHAREPOINT_SITE_HOST.trim();
        const sitePath = process.env.SHAREPOINT_SITE_PATH.trim().replace(/^\/?/, '/');
        const folderPath = (process.env.SHAREPOINT_FOLDER_PATH || process.env.SHAREPOINT_FILE_PATH).trim().replace(/^\/+/, '');
        const driveName = (process.env.SHAREPOINT_DRIVE_NAME || '').trim();

        const siteRes = await fetch(`https://graph.microsoft.com/v1.0/sites/${encodeURIComponent(host)}:${sitePath}`, { headers: authHeaders });
        if (!siteRes.ok) throw new Error(`SharePoint site lookup failed (${siteRes.status}): ${await siteRes.text()}`);
        const site = await siteRes.json();

        const driveId = await resolveDriveId(site.id, driveName, authHeaders);
        const encodedPath = folderPath.split('/').map(encodeURIComponent).join('/');
        childrenUrl = driveId
            ? `https://graph.microsoft.com/v1.0/drives/${driveId}/root:/${encodedPath}:/children`
            : `https://graph.microsoft.com/v1.0/sites/${site.id}/drive/root:/${encodedPath}:/children`;
    }

    const listRes = await fetch(childrenUrl, { headers: authHeaders });
    if (!listRes.ok) {
        throw new Error(`SharePoint folder listing failed (${listRes.status}): ${await listRes.text()}`);
    }
    const listJson = await listRes.json();
    const files = (listJson.value || []).filter(item => item.file && matchesFilter(item.name, projectNumber));

    const results = [];
    for (const fileItem of files) {
        results.push(await downloadGraphDriveItem(fileItem, authHeaders));
    }
    return results;
}

module.exports = {
    isSharePointConfigured,
    downloadSharePointFolderFiles
};
