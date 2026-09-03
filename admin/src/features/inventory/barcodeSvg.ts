const code128Patterns = [
  '212222',
  '222122',
  '222221',
  '121223',
  '121322',
  '131222',
  '122213',
  '122312',
  '132212',
  '221213',
  '221312',
  '231212',
  '112232',
  '122132',
  '122231',
  '113222',
  '123122',
  '123221',
  '223211',
  '221132',
  '221231',
  '213212',
  '223112',
  '312131',
  '311222',
  '321122',
  '321221',
  '312212',
  '322112',
  '322211',
  '212123',
  '212321',
  '232121',
  '111323',
  '131123',
  '131321',
  '112313',
  '132113',
  '132311',
  '211313',
  '231113',
  '231311',
  '112133',
  '112331',
  '132131',
  '113123',
  '113321',
  '133121',
  '313121',
  '211331',
  '231131',
  '213113',
  '213311',
  '213131',
  '311123',
  '311321',
  '331121',
  '312113',
  '312311',
  '332111',
  '314111',
  '221411',
  '431111',
  '111224',
  '111422',
  '121124',
  '121421',
  '141122',
  '141221',
  '112214',
  '112412',
  '122114',
  '122411',
  '142112',
  '142211',
  '241211',
  '221114',
  '413111',
  '241112',
  '134111',
  '111242',
  '121142',
  '121241',
  '114212',
  '124112',
  '124211',
  '411212',
  '421112',
  '421211',
  '212141',
  '214121',
  '412121',
  '111143',
  '111341',
  '131141',
  '114113',
  '114311',
  '411113',
  '411311',
  '113141',
  '114131',
  '311141',
  '411131',
  '211412',
  '211214',
  '211232',
  '2331112',
] as const;

const htmlEscapes: Readonly<Record<string, string>> = {
  '&': '&amp;',
  '<': '&lt;',
  '>': '&gt;',
  "'": '&#39;',
  '"': '&quot;',
};

export function renderCode128Svg(value: string, height = 54): string {
  const normalized = value.trim();
  if (!normalized) return '';
  const dataValues = Array.from(normalized, (character) => {
    const code = character.charCodeAt(0);
    if (code < 32 || code > 126) {
      throw new Error('Barcode contains unsupported non-ASCII characters.');
    }
    return code - 32;
  });

  const startCode = 104;
  const checksum =
    (startCode + dataValues.reduce((sum, code, index) => sum + code * (index + 1), 0)) % 103;
  const codes = [startCode, ...dataValues, checksum, 106];
  const quietZone = 10;
  const moduleWidth = 2;
  const totalModules = codes.reduce((sum, code) => {
    const pattern = code128Patterns[code];
    return sum + Array.from(pattern ?? '').reduce((inner, digit) => inner + Number(digit), 0);
  }, quietZone * 2);
  const width = totalModules * moduleWidth;
  let cursor = quietZone * moduleWidth;
  const rectangles: string[] = [];

  codes.forEach((code) => {
    const pattern = code128Patterns[code];
    if (!pattern) throw new Error('Barcode encoding failed.');
    Array.from(pattern).forEach((digit, index) => {
      const segmentWidth = Number(digit) * moduleWidth;
      if (index % 2 === 0) {
        rectangles.push(`<rect x="${cursor}" y="0" width="${segmentWidth}" height="${height}" />`);
      }
      cursor += segmentWidth;
    });
  });

  return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${width} ${height}" role="img" aria-label="Code 128 barcode ${escapeAttribute(normalized)}" preserveAspectRatio="none"><g fill="#07191b">${rectangles.join('')}</g></svg>`;
}

function escapeAttribute(value: string): string {
  return value.replace(/[&<>'"]/g, (character) => htmlEscapes[character] ?? character);
}
