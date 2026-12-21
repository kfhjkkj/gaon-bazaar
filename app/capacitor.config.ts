import { CapacitorConfig } from '@capacitor/cli';

const config: CapacitorConfig = {
  appId: 'in.gaonbazaar.app',
  appName: 'Gaon Bazaar',
  webDir: 'dist/app/browser',
  server: { androidScheme: 'https' },
};

export default config;
