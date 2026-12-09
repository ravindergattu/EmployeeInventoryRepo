import { defineConfig } from '@playwright/test';

export default defineConfig({
  testDir: './tests',
  reporter: [['list'], ['html', { open: 'never' }]],
  use: { baseURL: 'http://127.0.0.1:14200' },
  webServer: {
    command: 'npm start -- --host 127.0.0.1 --port 14200',
    url: 'http://127.0.0.1:14200',
    timeout: 120000
  }
});
