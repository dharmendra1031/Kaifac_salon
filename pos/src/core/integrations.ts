export interface BarcodeScannerGateway {
  start(onBarcode: (barcode: string) => void): Promise<void>;
  stop(): Promise<void>;
}

export interface ReceiptPrinterGateway {
  isAvailable(): Promise<boolean>;
  print(receiptPayload: string): Promise<void>;
}

export class DeferredBarcodeScannerGateway implements BarcodeScannerGateway {
  async start(): Promise<void> {
    throw new Error('Barcode hardware adapter is not configured.');
  }

  async stop(): Promise<void> {}
}

export class DeferredReceiptPrinterGateway implements ReceiptPrinterGateway {
  async isAvailable(): Promise<boolean> {
    return false;
  }

  async print(): Promise<void> {
    throw new Error('Receipt printer adapter is not configured.');
  }
}
