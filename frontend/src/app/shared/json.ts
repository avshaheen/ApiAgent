/** Makes a JSON string readable (indented). Returns the text unchanged if it isn't JSON, e.g. an error message. */
export function prettyJson(value: string | unknown): string {
  try {
    const parsed = typeof value === 'string' ? JSON.parse(value) : value;
    return JSON.stringify(parsed, null, 2);
  } catch {
    return String(value);
  }
}
