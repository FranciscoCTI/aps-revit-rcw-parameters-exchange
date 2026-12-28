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
        batchCancelled = true;
        if (activeWorkitems.size > 0) {
            const entries = Array.from(activeWorkitems.values());
            await Promise.allSettled(entries.map(e => cancelWorkitem(e.workitemId).catch(() => {})));
            console.log('Cancellation requested for active WorkItems');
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

const MAX_CONCURRENT_WORKITEMS = 4;
const activeWorkitems = new Map();
var sourceNode = null;
var activeDiscoveryLogKey = null;
var inputExcel = null;
var exporting = true;
var _fileInputForm = null;
var batchCancelled = false;
var disciplineAlertTimer = null;

const SOCKET_TOPIC_WORKITEM = 'Workitem-Notification';

socketio = io();
socketio.on('Workitem-Log', (data) => {
    if (!data || !data.line) return;
    let matchedEntry = null;
    for (const entry of activeWorkitems.values()) {
        if (entry.logKey && data.logKey === entry.logKey) {
            matchedEntry = entry;
            break;
        }
    }
    const isDiscovery = activeDiscoveryLogKey && data.logKey === activeDiscoveryLogKey;
    if (!matchedEntry && !isDiscovery) return;

    const prefix = matchedEntry ? '[LIVE][' + matchedEntry.projectName + '] ' : '[LIVE] ';
    appendDaLog(prefix + data.line);

    if (data.line.includes('Found GHD_Discipline=')) {
        showDisciplineAlert(true, (matchedEntry ? '[' + matchedEntry.projectName + '] ' : '') + data.line);
    } else if (data.line.includes("global parameter 'GHD_Discipline' not found") || data.line.includes("No models had a valid 'GHD_Discipline'")) {
        showDisciplineAlert(false, (matchedEntry ? '[' + matchedEntry.projectName + '] ' : '') + data.line);
    }
});

socketio.on(SOCKET_TOPIC_WORKITEM, (data) => {
    const entry = activeWorkitems.get(data.WorkitemId);
    if (!entry) return;

    const status = (data.Status || '').toLowerCase();
    appendDaLog('[' + entry.projectName + '] WorkItem status: ' + data.Status);
    if (data.ReportLog) {
        appendDaLog('--- [' + entry.projectName + '] Design Automation Report ---\n' + data.ReportLog);
    }

    if (status === 'completed' || status === 'failed' || status === 'cancelled') {
        finishActiveWorkitem(entry, status);
    }
});

function finishActiveWorkitem(entry, finalStatus) {
    if (entry.settled) return;
    entry.settled = true;
    if (entry.pollTimer) {
        clearInterval(entry.pollTimer);
        entry.pollTimer = null;
    }
    activeWorkitems.delete(entry.workitemId);
    if (entry.deferred) {
        const def = entry.deferred;
        entry.deferred = null;
        def.resolve(finalStatus);
    }
}

async function startWorkitem() {
    const instanceTree = $('#sourceHubs').jstree(true);
    if (instanceTree == null) {
        alert('Can not get the user hub');
        return;
    }

    sourceNode = instanceTree.get_selected(true)[0];
    const isHubNode = sourceNode != null && (sourceNode.type === 'bim360Hubs' || (typeof sourceNode.id === 'string' && sourceNode.id.includes('/hubs/') && !sourceNode.id.includes('/projects/')));
    if (!isHubNode) {
        alert('Please select a Hub from the tree.');
        return;
    }
    await runHubExtraction(sourceNode);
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
            console.log(err);
            def.reject(err);
        }
    });
    return def.promise();
}

function startWorkitemPolling(entry) {
    const workitemId = entry.workitemId;
    entry.pollStartTime = Date.now();
    entry.lastHeartbeatAt = entry.pollStartTime;
    entry.lastPolledStatus = null;

    entry.pollTimer = setInterval(async function () {
        if (entry.settled || !activeWorkitems.has(workitemId)) {
            if (entry.pollTimer) {
                clearInterval(entry.pollTimer);
                entry.pollTimer = null;
            }
            return;
        }
        try {
            const res = await $.getJSON('/api/aps/da4revit/v1/revit/' + encodeURIComponent(workitemId));
            const st = (res.status || '').toLowerCase();
            if (st && st !== entry.lastPolledStatus) {
                entry.lastPolledStatus = st;
                entry.lastHeartbeatAt = Date.now();
                appendDaLog('[' + entry.projectName + '] Polled APS status: ' + res.status);
            } else if ((st === 'pending' || st === 'inprogress') && Date.now() - entry.lastHeartbeatAt >= 30000) {
                entry.lastHeartbeatAt = Date.now();
                const secs = Math.floor((entry.lastHeartbeatAt - entry.pollStartTime) / 1000);
                const mins = Math.floor(secs / 60);
                const rem = secs % 60;
                appendDaLog('[' + entry.projectName + '] Still running (' + res.status + ')... ' + mins + 'm ' + rem + 's elapsed');
            }
            if (st && st !== 'pending' && st !== 'inprogress') {
                if (entry.pollTimer) {
                    clearInterval(entry.pollTimer);
                    entry.pollTimer = null;
                }
                setTimeout(function () {
                    if (!entry.settled) {
                        if (res.reportLog) {
                            appendDaLog('--- [' + entry.projectName + '] Design Automation Report (via polling) ---\n' + res.reportLog);
                        }
                        const mapped = st === 'success' ? 'completed' : (st === 'cancelled' ? 'cancelled' : 'failed');
                        finishActiveWorkitem(entry, mapped);
                    }
                }, 4000);
            }
        } catch (err) {
            console.log('Polling error for ' + entry.projectName + ':', err);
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
            setProgress(10, 'parametersUpdateProgressBar');
            statusText.innerHTML = "<h4>Step 1/3: Discovering projects in Hub</h4>";
            upgradeBtnElm.disabled = true;
            cancelBtnElm.disabled = true;
            break;
        case "pending":
            setProgress(30, 'parametersUpdateProgressBar');
            statusText.innerHTML = "<h4>Step 2/3: Running Design Automation" + (extraInfo ? ' (' + extraInfo + ')' : '') + "</h4>";
            upgradeBtnElm.disabled = true;
            cancelBtnElm.disabled = false;
            break;
        case "completed":
            setProgress(100, 'parametersUpdateProgressBar');
            statusText.innerHTML = "<h4>Step 3/3: Done, Check in Autodesk Docs</h4>";
            upgradeBtnElm.disabled = false;
            cancelBtnElm.disabled = true;
            break;
        case "failed":
            setProgress(0, 'parametersUpdateProgressBar');
            statusText.innerHTML = "<h4>Failed to process Excel</h4>";
            upgradeBtnElm.disabled = false;
            cancelBtnElm.disabled = true;
            break;
        case "cancelled":
            setProgress(0, 'parametersUpdateProgressBar');
            statusText.innerHTML = "<h4>The operation is cancelled</h4>";
            upgradeBtnElm.disabled = false;
            cancelBtnElm.disabled = true;
            break;
    }
}

function setProgress(percent, progressbarId) {
    let progressBar = document.getElementById(progressbarId);
    progressBar.style = "width: " + percent + "%;";
    if (percent === 100) {
        progressBar.parentElement.className = "progress progress-striped";
    } else {
        progressBar.parentElement.className = "progress progress-striped active";
    }
}

async function runHubExtraction(hubNode) {
    const hubStartTime = Date.now();
    batchCancelled = false;
    $('#disciplineAlert').hide().removeClass('alert alert-success alert-danger').text('');
    $('#daLogPanel').text('');
    const hubParts = (hubNode.id || '').split('/');
    const hubId = decodeURIComponent(hubParts[hubParts.length - 1] || '');
    appendDaLog('Discovering projects in Hub: ' + (hubNode.text || hubId) + '...');
    updateStatus('started');

    const discoveryLogKey = 'disc_' + Date.now().toString(36);
    activeDiscoveryLogKey = discoveryLogKey;
    let discovery;
    try {
        discovery = await $.getJSON('/api/aps/da4revit/v1/hub/projects', { hubId, logKey: discoveryLogKey });
    } catch (err) {
        activeDiscoveryLogKey = null;
        appendDaLog('ERROR discovering hub projects: ' + (err?.responseText || err?.statusText || JSON.stringify(err)));
        updateStatus('failed');
        return;
    }
    activeDiscoveryLogKey = null;

    const projects = discovery?.projects || [];
    appendDaLog('Found ' + projects.length + ' project(s) in hub.');

    const runnable = [];
    for (const p of projects) {
        if (p.skipReason || !p.dataFolderId || !p.models || p.models.length === 0) {
            appendDaLog('SKIP [' + p.projectName + ']: ' + (p.skipReason || 'No runnable models'));
        } else {
            appendDaLog('READY [' + p.projectName + ']: ' + p.models.length + ' .rvt model(s), ' + (p.contentFiles?.length || 0) + ' Content Excel file(s)');
            runnable.push(p);
        }
    }

    if (runnable.length === 0) {
        appendDaLog('No runnable projects found in this hub. (Total time: ' + formatElapsed(Date.now() - hubStartTime) + ')');
        updateStatus('failed');
        return;
    }

    const workerCount = Math.min(MAX_CONCURRENT_WORKITEMS, runnable.length);
    appendDaLog('Starting parallel execution for ' + runnable.length + ' project(s) with concurrency = ' + workerCount + '...');
    updateStatus('pending', '0/' + runnable.length + ' done');

    let nextIndex = 0;
    let completedCount = 0;
    let failedCount = 0;

    async function runWorker() {
        while (!batchCancelled) {
            const idx = nextIndex++;
            if (idx >= runnable.length) break;
            const proj = runnable[idx];
            appendDaLog('[' + (idx + 1) + '/' + runnable.length + '] Submitting project: ' + proj.projectName);
            try {
                const res = await $.ajax({
                    url: '/api/aps/da4revit/v1/revit/project-excel',
                    type: 'POST',
                    contentType: 'application/json',
                    dataType: 'json',
                    data: JSON.stringify(proj)
                });
                const entry = {
                    workitemId: res.workItemId,
                    projectName: proj.projectName,
                    logKey: res.logKey || null,
                    pollTimer: null,
                    lastPolledStatus: null,
                    pollStartTime: Date.now(),
                    lastHeartbeatAt: Date.now(),
                    deferred: $.Deferred(),
                    settled: false
                };
                activeWorkitems.set(entry.workitemId, entry);
                appendDaLog('[' + proj.projectName + '] WorkItem submitted: ' + res.workItemId + ' (' + res.workItemStatus + ') for ' + res.modelCount + ' model(s)');
                startWorkitemPolling(entry);
                const finalStatus = await entry.deferred.promise();
                if (finalStatus === 'completed') completedCount++;
                else failedCount++;
            } catch (err) {
                failedCount++;
                appendDaLog('ERROR on project ' + proj.projectName + ': ' + (err?.responseText || err?.statusText || JSON.stringify(err)));
            }
            const doneCount = completedCount + failedCount;
            const pct = Math.max(30, Math.min(99, Math.round((doneCount / runnable.length) * 100)));
            setProgress(pct, 'parametersUpdateProgressBar');
            $('#statusText').html('<h4>Step 2/3: Running Design Automation (' + doneCount + '/' + runnable.length + ' done)</h4>');
        }
    }

    await Promise.all(Array.from({ length: workerCount }, () => runWorker()));

    const totalTime = formatElapsed(Date.now() - hubStartTime);
    if (batchCancelled) {
        appendDaLog('\n=== Hub extraction cancelled (Total time: ' + totalTime + ', Succeeded: ' + completedCount + ', Failed: ' + failedCount + ') ===');
        updateStatus('cancelled');
    } else {
        appendDaLog('\n=== Hub extraction finished (Total time: ' + totalTime + ', Succeeded: ' + completedCount + ', Failed: ' + failedCount + ') ===');
        updateStatus(failedCount > 0 ? 'failed' : 'completed');
    }
}

function formatElapsed(ms) {
    const totalSecs = Math.floor(ms / 1000);
    const hrs = Math.floor(totalSecs / 3600);
    const mins = Math.floor((totalSecs % 3600) / 60);
    const secs = totalSecs % 60;
    return hrs > 0 ? `${hrs}h ${mins}m ${secs}s` : `${mins}m ${secs}s`;
}

function showDisciplineAlert(isPositive, message) {
    const el = $('#disciplineAlert');
    if (el.length) {
        if (disciplineAlertTimer) {
            clearTimeout(disciplineAlertTimer);
            disciplineAlertTimer = null;
        }
        el.stop(true, true)
            .removeClass('alert-success alert-danger')
            .addClass('alert ' + (isPositive ? 'alert-success' : 'alert-danger'))
            .text((isPositive ? '[OK] ' : '[MISSING] ') + message)
            .show();
        disciplineAlertTimer = setTimeout(() => {
            el.fadeOut(300);
            disciplineAlertTimer = null;
        }, 5000);
    }
    playAlertTone(isPositive);
}

function playAlertTone(isPositive) {
    try {
        const AudioCtx = window.AudioContext || window.webkitAudioContext;
        if (!AudioCtx) return;
        const ctx = new AudioCtx();
        const freqs = isPositive ? [523.25, 659.25] : [329.63, 246.94];
        freqs.forEach((freq, idx) => {
            const osc = ctx.createOscillator();
            const gain = ctx.createGain();
            osc.type = isPositive ? 'sine' : 'triangle';
            osc.frequency.value = freq;
            gain.gain.setValueAtTime(0.12, ctx.currentTime + idx * 0.14);
            gain.gain.exponentialRampToValueAtTime(0.001, ctx.currentTime + idx * 0.14 + 0.18);
            osc.connect(gain);
            gain.connect(ctx.destination);
            osc.start(ctx.currentTime + idx * 0.14);
            osc.stop(ctx.currentTime + idx * 0.14 + 0.19);
        });
    } catch (e) { }
}
