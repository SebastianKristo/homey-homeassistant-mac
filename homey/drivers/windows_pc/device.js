'use strict';

const MacDevice = require('../../lib/MacDevice');
const MacBridgeClient = require('../../lib/MacBridgeClient');

class WindowsDevice extends MacDevice {
  onDiscoveryResult(result) {
    return result.txt?.platform === 'windows' && result.txt.id === this.getData().id;
  }

  onDiscoveryAvailable(result) {
    return this.onDiscoveryAddressChanged(result);
  }

  async onDiscoveryAddressChanged(result) {
    if (!this.onDiscoveryResult(result)) return;
    try {
      await this.tryAddress(result.address, result.port);
    } catch (err) {
      this.log('Could not verify discovered PC:', err.message);
    }
  }

  async tryAddress(host, port) {
    const current = this.client;
    if (!current || !host || this.checking) return false;
    port = Number(port) || current.port;
    if (host === current.host && port === current.port) return false;

    // Discovery is unauthenticated. Require a signed reply from the paired PC.
    this.checking = true;
    try {
      const next = new MacBridgeClient({ host, port, token: current.token });
      const status = await next.status();
      if (current !== this.client || status.device?.id !== this.getData().id
          || status.device.platform !== 'windows') return false;
      await this.setSettings({ host, port });
      if (current !== this.client) return false;
      this.client = next;
      this.applyStatus(status);
      return true;
    } finally {
      this.checking = false;
    }
  }

  async poll() {
    const current = this.client;
    if (!current || this.polling === current) return;
    this.polling = current;
    try {
      const status = await current.status();
      if (this.client === current) this.applyStatus(status);
    } catch (err) {
      if (this.client !== current) return;
      // Also recover if Homey missed the event while the app was restarting.
      try {
        const pc = this.driver.discovered().find(d => d.id === this.getData().id);
        if (pc && await this.tryAddress(pc.host, pc.port)) return;
      } catch (discoveryError) {
        this.log('Rediscovery failed:', discoveryError.message);
      }
      if (this.client === current) this.setOffline(err);
    } finally {
      if (this.polling === current) this.polling = null;
    }
  }

  onDeleted() {
    this.client = null;
    super.onDeleted();
  }
}

module.exports = WindowsDevice;
