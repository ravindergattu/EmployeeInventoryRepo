import { expect, test } from '@playwright/test';

test('loads the inventory and navigates to history', async ({ page }) => {
  await page.route('**/api/employees', route => route.fulfill({ json: [
    { id: 1, name: 'Pilot Employee', email: 'pilot@example.test', department: 'QA', active: true, addressLine1: '42 Test Lane' },
    { id: 2, name: 'Legacy Employee', email: 'legacy@example.test', department: 'QA', active: true, addressLine1: null }
  ] }));
  await page.route('**/api/assets', route => route.fulfill({ json: [] }));
  await page.route('**/api/history', route => route.fulfill({ json: [] }));
  await page.goto('/');
  await expect(page.getByText('Pilot Employee', { exact: true })).toBeVisible();
  await expect(page.getByRole('columnheader', { name: 'Address', exact: true })).toBeVisible();
  await expect(page.getByRole('row', { name: /Pilot Employee/ }).getByRole('cell', { name: '42 Test Lane', exact: true })).toBeVisible();
  await expect(page.getByRole('row', { name: /Legacy Employee/ }).getByRole('cell', { name: '—', exact: true })).toBeVisible();
  await page.getByRole('button', { name: 'History', exact: true }).click();
  await expect(page.getByText('Pilot Employee', { exact: true })).toHaveCount(0);
});
