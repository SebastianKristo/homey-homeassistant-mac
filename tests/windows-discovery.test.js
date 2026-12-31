'use strict';

const test = require('node:test');
const assert = require('node:assert/strict');
const http = require('node:http');
const crypto = require('node:crypto');
const Module = require('node:module');
const load = Module._load;
Module._load = function (name, ...args) {
  return name === 'homey' ? { Device: class {} } : load.call(this, name, ...args);
};
const WindowsDevice = require('../homey/drivers/windows_pc/device');
Module._load = load;

for (const scenario of ['missed event', 'wrong id', 'wrong signature', 'late response']) {
  test(scenario, async t => {
    const server = http.createServer((req, res) => {
      const body = JSON.stringify({ device: {
        id: scenario === 'wrong id' ? 'another' : 'paired', platform: 'windows',
      } });
      const hash = crypto.createHash('sha256').update(body).digest('hex');
      const key = scenario === 'wrong signature' ? 'invalid' : 'test';
      const signature = crypto.createHmac('sha256', key)
        .update(['MacBridge-v1-response', req.headers['x-macbridge-nonce'], '200', hash].join('\n'))
        .digest('hex');
      res.setHeader('X-MacBridge-Signature', signature);
      res.end(body);
    });
    await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
    t.after(() => server.close());
    const endpoint = { host: '127.0.0.1', port: server.address().port };
    const device = new WindowsDevice();
    let saved;
    let online;
    let fail;
    device.client = { token: 'test', status: () => new Promise((_, reject) => { fail = reject; }) };
    device.driver = { discovered: () => [{ id: 'paired', ...endpoint }] };
    device.getData = () => ({ id: 'paired' });
    device.log = () => {};
    device.setSettings = async value => { saved = value; };
    device.applyStatus = () => { online = true; };
    device.setOffline = () => { online = false; };
    const pending = device.poll();
    if (scenario === 'late response') {
      await device.onDiscoveryAddressChanged({
        address: endpoint.host, port: endpoint.port, txt: { platform: 'windows', id: 'paired' },
      });
      assert.deepEqual(saved, endpoint);
    }
    fail(new Error('Old IP unreachable'));
    await pending;
    const valid = !scenario.startsWith('wrong');
    assert.deepEqual(saved, valid ? endpoint : undefined);
    assert.equal(online, valid);
  });
}
