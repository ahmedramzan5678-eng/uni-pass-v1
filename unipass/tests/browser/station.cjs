const { chromium } = require('playwright');
const fs = require('node:fs');
const path = require('node:path');
const { randomUUID } = require('node:crypto');
const config = JSON.parse(fs.readFileSync(0, 'utf8'));
const url = config.origin + '/station.html';
let step = 'launch', count = 0;
function check(condition, label) {
  if (!condition) throw Error(label);
  count++;
}
async function main() {
  const browser = await chromium.launch({channel:'chrome', headless:true});
  try {
    const context = await browser.newContext({ viewport:{width:390,height:844}, isMobile:true, hasTouch:true });
    const phone = await context.newPage();
    phone.setDefaultTimeout(6000);
    const errors = [];
    phone.on('pageerror', () => errors.push(true));
    const fixture = fs.readFileSync(path.resolve(__dirname, '../../src/UniPass.FaceService/tests/synthetic/avatar.jpg'));
    await phone.route('**/synthetic.jpg', route => route.fulfill({contentType:'image/jpeg',body:fixture}));
    await phone.addInitScript(() => {
      window.failure = 'NotAllowedError';
      navigator.mediaDevices.getUserMedia = async options => {
        if (options.video.facingMode.exact !== 'user' || options.audio !== false) throw Error('constraints');
        if (window.failure) throw new DOMException('', window.failure);
        const image = new Image();
        image.src = '/synthetic.jpg';
        await image.decode();
        const canvas = document.createElement('canvas');
        canvas.width = image.width;
        canvas.height = image.height;
        const stream = canvas.captureStream(12);
        const draw = () => canvas.getContext('2d').drawImage(image,0,0);
        draw();
        const timer = setInterval(() => {
          if (!stream.active) clearInterval(timer);
          else draw();
        }, 80);
        window.track = stream.getVideoTracks()[0];
        return stream;
      };
    });
    step = 'secure mobile page';
    const response = await phone.goto(url);
    check(response.status() === 200 && await phone.evaluate(() => isSecureContext), 'secure origin');
    check(await phone.evaluate(() => document.documentElement.scrollWidth <= innerWidth), 'mobile width');
    check((await response.allHeaders())['permissions-policy']?.includes('camera=(self)'), 'camera permission policy');
    const status = async text => {
      await phone.locator('#message').filter({hasText:text}).waitFor();
      check(true, text);
    };
    step = 'permission denied';
    await phone.click('#start');
    await status('permission denied');
    step = 'camera absent';
    await phone.evaluate(() => window.failure = 'NotFoundError');
    await phone.click('#start');
    await status('Front camera unavailable');
    await phone.evaluate(() => window.failure = '');

    step = 'navigation and validation';
    await phone.click('#readerLink');
    await phone.locator('#readerFields:visible').waitFor();
    check(await phone.isVisible('#card') && !(await phone.isVisible('#preview')), 'switch to reader');
    await phone.click('#submit');
    check(await phone.evaluate(() => !document.querySelector('form').checkValidity()), 'required inputs');
    await phone.click('#cameraLink');
    await phone.locator('#preview:visible').waitFor();
    check(await phone.isDisabled('#submit') && await phone.isHidden('#card'), 'switch to camera');
    step = 'camera disconnected';
    await phone.click('#start');
    await phone.locator('#submit:enabled').waitFor();
    await phone.evaluate(()=>window.track.dispatchEvent(new Event('ended')));
    await status('Camera disconnected');
    check(await phone.evaluate(()=>window.track.readyState==='ended' && !document.querySelector('video').srcObject),'detached camera cleanup');
    step = 'reader tab';
    const reader = await context.newPage();
    reader.setDefaultTimeout(8000);
    step = 'reader load';
    await reader.goto(url + '#reader');
    step = 'reader visibility';
    check(await reader.isVisible('#readerFields') && !(await reader.isVisible('#preview')), 'reader UI');
    step = 'reader fields';
    await reader.fill('#device', config.reader.id);
    await reader.fill('#key', config.reader.credential);
    await reader.fill('#session', String(config.session));
    await reader.fill('#card', 'DEMO-0001');
    step='delayed reader response';
    let releaseScan;
    const paused=new Promise(resolve=>{releaseScan=resolve});
    await reader.route('**/scan',async route=>{await paused;await route.abort('internetdisconnected')},{times:1});
    const readStarted=reader.waitForRequest('**/scan');
    await reader.click('#submit');
    await readStarted;
    try {check(await reader.isDisabled('#submit'),'duplicate input blocked while awaiting response');}
    finally {releaseScan();}
    await reader.locator('#message').filter({hasText:'Check the official record'}).waitFor();
    check(await reader.textContent('#ticket')==='' && await reader.isEnabled('#submit'),'reader disconnect with no ticket or automatic replay');
    step = 'reader submit';
    await reader.click('#submit');
    step = 'reader acknowledgement';
    await reader.locator('#message.ok').waitFor();
    const ticket = await reader.textContent('#ticket');
    check(ticket.length === 36, 'transaction ID');
    await phone.fill('#device', config.camera.id);
    await phone.fill('#key', config.camera.credential);
    await phone.fill('#attempt', ticket);
    if (process.env.UNIPASS_TEST_EVIDENCE) {
      await phone.screenshot({path:path.join(process.env.UNIPASS_TEST_EVIDENCE,'station-preview.png'),fullPage:true,
        mask:[phone.locator('input')]});
    }
    const run = async () => {
      await phone.click('#start');
      await phone.locator('#submit:enabled').waitFor();
      await phone.click('#submit');
    };

    step = 'expired scan and pending state';
    let release;
    const waitForRelease = new Promise(resolve => { release = resolve; });
    await phone.route('**/capture/**', async route => {
      await waitForRelease;
      await route.fulfill({status:410, json:{}});
    }, {times:1});
    await run();
    try {
      await status('Verifying the capture');
      check(await phone.isDisabled('#submit') && await phone.isDisabled('#start'), 'busy controls');
    } finally { release(); }
    await status('Scan expired');
    step = 'incomplete receipt';
    await phone.route('**/capture/**', route => route.fulfill({status:200, json:{}}), {times:1});
    await run();
    await status('Check the official record');
    step = 'offline';
    // Loss of connectivity releases the preview before a submission can start.
    await phone.click('#start');
    await phone.locator('#submit:enabled').waitFor();
    await context.setOffline(true);
    await status('Offline');
    check(await phone.isDisabled('#submit') && await phone.evaluate(() => !document.querySelector('video').srcObject),
      'offline releases camera and prevents capture');
    await context.setOffline(false);
    step = 'unconfirmed upload';
    await phone.route('**/capture/**', route => route.abort('internetdisconnected'), {times:1});
    await run();
    await status('Check the official record');
    step = 'timeout feedback';
    await phone.route('**/capture/**', route => route.fulfill({status:504, json:{}}), {times:1});
    await run();
    await status('timed out');
    step = 'unauthorized capture';
    await phone.fill('#key', randomUUID().replaceAll('-','').repeat(2));
    await run();
    await status('Credential rejected');
    check(await phone.inputValue('#key') === '', 'cleared credential');
    step = 'real capture';
    await phone.fill('#key', config.camera.credential);
    await run();
    await status('Attendance recorded');
    check(await phone.evaluate(() => window.track.readyState === 'ended' && !document.querySelector('video').srcObject),
      'camera cleanup');
    check(await phone.evaluate(() => !localStorage.length && !sessionStorage.length), 'no storage');
    check(await phone.inputValue('#attempt') === '', 'scan reset');
    await phone.click('#reset');
    check(await phone.inputValue('#key') === '' && !errors.length, 'manual reset and errors');
    console.log('Browser checks: ' + count + ' passed on Chrome ' + browser.version());
  } finally { await browser.close(); }
}
main().catch(error => {
  // Never print a Playwright call log since it can include device fields.
  console.error('Browser failure at ' + step + ' (' + error.name + ')' + (error.stack?.match(/station[.]cjs:\d+:\d+/)?.[0] || ''));
  process.exitCode = 1;
});
