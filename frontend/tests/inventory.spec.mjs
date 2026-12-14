import { expect, test } from '@playwright/test';

test('loads the inventory and navigates to history', async ({ page }) => {
  await page.route('**/api/employees', route => route.fulfill({ json: [
    { id: 1, name: 'Pilot Employee', email: 'pilot@example.test', department: 'QA', active: true }
  ] }));
  await page.route('**/api/assets', route => route.fulfill({ json: [] }));
  await page.route('**/api/history', route => route.fulfill({ json: [] }));
  await page.goto('/');
  await expect(page.getByText('Pilot Employee', { exact: true })).toBeVisible();
  await page.getByRole('button', { name: 'History', exact: true }).click();
  await expect(page.getByText('Pilot Employee', { exact: true })).toHaveCount(0);
});

test('saves and reopens Phone in employee details', async ({ page }) => {
  let employee = { id: 1, name: 'Phone fixture', email: 'phone@example.test', department: 'QA', active: true };
  await page.route('**/api/employees', async route => {
    if (route.request().method() === 'POST') {
      const update = route.request().postDataJSON();
      expect(update).toMatchObject({ id: 1, phone: '+91 1234567890' });
      employee = { ...employee, ...update };
      return route.fulfill({ json: employee.id });
    }
    await route.fulfill({ json: [employee] });
  });
  await page.route('**/api/assets', route => route.fulfill({ json: [] }));
  await page.route('**/api/history', route => route.fulfill({ json: [] }));
  await page.goto('/');
  await page.getByRole('button', { name: 'Edit' }).click();
  const phone = page.getByRole('textbox', { name: 'Phone' });
  await expect(phone).toHaveValue('');
  await phone.fill('+91 1234567890');
  const saved = page.waitForResponse(response => response.url().endsWith('/api/employees') && response.request().method() === 'POST');
  const reloaded = page.waitForResponse(response => response.url().endsWith('/api/employees') && response.request().method() === 'GET');
  await page.getByRole('button', { name: 'Save' }).click();
  expect((await saved).ok()).toBe(true);
  expect((await reloaded).ok()).toBe(true);
  await expect(phone).toHaveValue('');
  await page.getByRole('button', { name: 'Edit' }).click();
  await expect(phone).toHaveValue('+91 1234567890');
});
