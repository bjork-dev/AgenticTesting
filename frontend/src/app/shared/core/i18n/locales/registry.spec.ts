import { pt_BR } from './pt-br';
import { pt_PT } from './pt-pt';
import { getPresetLocale } from './registry';

describe('getPresetLocale', () => {
  it.each(['pt-PT', 'pt-pt', 'pt_PT', 'PT_pt'])(
    'resolves the Portuguese Portugal preset for %s',
    (locale) => {
      expect(getPresetLocale(locale)).toBe(pt_PT);
    },
  );

  it('falls back to the language preset when no regional preset exists', () => {
    expect(getPresetLocale('pt-AO')).toBe(pt_BR);
  });

  it('returns undefined for empty or unknown locales', () => {
    expect(getPresetLocale('')).toBeUndefined();
    expect(getPresetLocale('xx-YY')).toBeUndefined();
  });
});
