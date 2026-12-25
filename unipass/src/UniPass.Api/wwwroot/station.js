'use strict';
const byId = id => document.getElementById(id);
const video = document.querySelector('video');
const form = document.querySelector('form');
const uuid = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;
let reader, stream, pending, generation = 0, idle;

function tell(text, kind = '') {
  byId('message').textContent = text;
  byId('message').className = kind;
}
function stop() {
  clearTimeout(idle);
  stream?.getTracks().forEach(track => track.stop());
  stream = null;
  video.srcObject = null;
  byId('placeholder').hidden = false;
  byId('start').hidden = reader;
  byId('start').disabled = false;
  byId('submit').disabled = !reader;
}
function reset() {
  generation++;
  pending?.abort();
  pending = null;
  reader = location.hash === '#reader';
  stop();
  HTMLFormElement.prototype.reset.call(form);
  byId('key').value = '';
  byId('ticket').textContent = '';
  byId('preview').hidden = reader;
  byId('attemptField').hidden = reader;
  byId('readerFields').hidden = !reader;
  byId('attempt').required = !reader;
  byId('card').required = byId('session').required = reader;
  document.body.classList.toggle('reader', reader);
  byId('cameraLink').setAttribute('aria-current', String(!reader));
  byId('readerLink').setAttribute('aria-current', String(reader));
  byId('title').textContent = reader ? 'Simulate a card scan' : 'Verify attendance';
  byId('submit').textContent = reader ? 'Simulate scan' : 'Capture and verify';
  byId('hint').textContent = reader ? 'Use a registered demo card. Pass the transaction ID to the paired camera station.'
    : 'Use the dedicated camera with a permitted fixture. Enter the transaction ID from the reader.';
  tell(reader ? 'No physical reader is connected to this simulator.' : 'Waiting for a scan.');
}
function offline() {
  // A transmitted scan can still commit. Retain the in-flight lock and wait for
  // a receipt or the existing deadline. Never resubmit on reconnect.
  if (pending) {
    tell('Offline. Waiting for confirmation. Check the official record before retrying.', 'error');
    return;
  }
  generation++;
  stop();
  tell('Offline. Preview stopped. No new request was sent.', 'error');
}
window.addEventListener('offline', offline);
byId('start').onclick = async () => {
  if (pending) return;
  if (!navigator.onLine) return offline();
  if (!window.isSecureContext || !navigator.mediaDevices?.getUserMedia)
    return tell('Camera unavailable. Use a trusted HTTPS origin and check camera support.', 'error');
  const current = ++generation;
  byId('start').disabled = true;
  tell('Waiting for camera permission…');
  try {
    const media = await navigator.mediaDevices.getUserMedia({ video: { facingMode: { exact: 'user' } }, audio: false });
    if (current !== generation) { media.getTracks().forEach(track => track.stop()); return; }
    stream = media;
    for (const track of media.getVideoTracks()) track.addEventListener('ended', () => {
      if (stream !== media || current !== generation) return;
      stop();
      tell('Camera disconnected. Reconnect and enable it again.', 'error');
    }, {once:true});
    video.srcObject = media;
    await video.play();
    if (current !== generation || stream !== media) return;
    byId('placeholder').hidden = byId('start').hidden = true;
    byId('submit').disabled = false;
    tell('Camera ready. Centre one face in the frame.');
    idle = setTimeout(() => { stop(); tell('Preview timed out. Enable the camera again.', 'error'); }, 90000);
  } catch (e) {
    if (current !== generation) return;
    stop();
    tell(e.name === 'NotAllowedError' ? 'Camera permission denied. Allow access in site settings.' :
      'Front camera unavailable. Check the camera and try again.', 'error');
  }
};
async function photo() {
  if (!stream || !video.videoWidth) throw new Error('Camera unavailable.');
  const frame = document.createElement('canvas');
  const scale = Math.min(1, 1280 / Math.max(video.videoWidth, video.videoHeight));
  frame.width = Math.round(video.videoWidth * scale);
  frame.height = Math.round(video.videoHeight * scale);
  frame.getContext('2d').drawImage(video, 0, 0, frame.width, frame.height);
  const blob = await new Promise(resolve => frame.toBlob(resolve, 'image/jpeg', 0.92));
  frame.width = frame.height = 0;
  if (!blob || blob.size > 4194304) throw new Error('Invalid capture.');
  return blob;
}
form.onsubmit = async event => {
  event.preventDefault();
  if (pending) return;
  const device = byId('device').value.trim();
  const token = byId('attempt').value.trim();
  const credential = byId('key').value;
  if (!uuid.test(device) || !/^[a-f0-9]{64}$/i.test(credential) || (!reader && !uuid.test(token)))
    return tell('Check the device ID, credential and scan details.', 'error');
  if (!navigator.onLine) { stop(); return tell('Offline. No attendance was submitted.', 'error'); }
  const current = generation;
  const controller = pending = new AbortController();
  const timer = setTimeout(() => controller.abort(), 15000);
  byId('submit').disabled = true;
  byId('ticket').textContent = '';
  tell(reader ? 'Checking the card…' : 'Verifying the capture…');
  try {
    const body = reader ? JSON.stringify({ sessionId: Number(byId('session').value), code: byId('card').value.trim() }) : await photo();
    if (current !== generation) return;
    if (controller.signal.aborted || !navigator.onLine || document.hidden) {
      return tell('Capture interrupted. No new request was sent. Check the connection and try again.', 'error');
    }
    stop();
    byId('submit').disabled = byId('start').disabled = true;
    const headers = { 'X-Device-Credential': credential, 'Content-Type': reader ? 'application/json' : 'image/jpeg' };
    if (!reader) headers['X-Correlation-ID'] = token;
    const response = await fetch('/api/station/' + device + (reader ? '/scan' : '/capture/' + token),
      { method: 'POST', headers, body, signal: controller.signal, credentials: 'omit', redirect: 'error', cache: 'no-store' });
    const data = await response.json().catch(() => ({}));
    if (current !== generation) return;
    if (!response.ok) {
      const errors = {400:'Invalid scan or capture.',401:'Credential rejected. Contact the operator.',403:'Device or record is not eligible.',
        409:data.title === 'Attendance already marked for this class.' ? data.title : 'Request already used or under review.',
        410:'Scan expired. Scan the card again.',413:'Image too large.',415:'Unsupported image.',422:'Face verification failed. Ask the teacher for help.',
        429:'Too many requests. Wait before retrying.',502:'Invalid verifier reply.',503:'Service unavailable.',504:'Verification timed out.'};
      if (response.status === 401) byId('key').value = '';
      return tell(errors[response.status] || 'Unable to confirm. Check the record before retrying.', 'error');
    }
    if (data.mode !== 'DEMO MODE' || !/^[A-F0-9]{64}$/.test(data.nextCredential) ||
        !(reader ? uuid.test(data.correlationId) : uuid.test(data.recordId) && data.status === 'Present'))
      throw new Error('Invalid receipt');
    byId('key').value = data.nextCredential;
    byId('attempt').value = byId('card').value = '';
    if (reader) byId('ticket').textContent = data.correlationId;
    tell(reader ? 'Scan accepted. Share this ID with the camera within 90 seconds.' : 'Present · Attendance recorded.', 'ok');
  } catch (e) {
    if (current === generation)
      tell((e.name === 'AbortError' ? 'Request timed out.' : 'Connection or capture failed.') +
        ' Check the official record before retrying.', 'error');
  } finally {
    clearTimeout(timer);
    if (current === generation) { pending = null; stop(); }
  }
};
byId('reset').onclick = reset;
window.addEventListener('hashchange', reset);
window.addEventListener('pagehide', reset);
document.addEventListener('visibilitychange', () => {
  if (document.hidden && !pending) {
    generation++;
    stop();
    if (!reader) tell('Preview stopped. Enable the camera to resume.');
  }
});
reset();
