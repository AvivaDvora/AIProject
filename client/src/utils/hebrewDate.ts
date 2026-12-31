import { HDate } from '@hebcal/core';

/**
 * Formats an ISO date (yyyy-MM-dd) as a Hebrew date in gematriya,
 * e.g. "2027-01-08" -> "כ״ט טבת תשפ״ז".
 */
export function formatHebrewDate(isoDate: string): string {
  if (!isoDate) return '';
  const [y, m, d] = isoDate.split('-').map(Number);
  if (!y || !m || !d) return isoDate;
  const hd = new HDate(new Date(y, m - 1, d));
  return hd.renderGematriya(true);
}

/** Hebrew date + the Gregorian date in parentheses. */
export function formatHebrewDateWithGregorian(isoDate: string): string {
  if (!isoDate) return '';
  return `${formatHebrewDate(isoDate)} (${isoDate})`;
}
