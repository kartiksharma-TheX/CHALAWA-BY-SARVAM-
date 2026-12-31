import * as SecureStore from 'expo-secure-store';
import { Platform } from 'react-native';

// Android emulator -> host machine is 10.0.2.2. Override in Settings or via
// EXPO_PUBLIC_CHITRA_API_URL for a real device / deployed backend.
export const DEFAULT_API_URL =
  process.env.EXPO_PUBLIC_CHITRA_API_URL ||
  (Platform.OS === 'android' ? 'http://10.0.2.2:4000' : 'http://localhost:4000');

let baseUrl = DEFAULT_API_URL;
let token: string | null = null;

export function setApiUrl(url: string) {
  baseUrl = url.replace(/\/$/, '');
}
export function getApiUrl() {
  return baseUrl;
}
export function setToken(t: string | null) {
  token = t;
}
export function getToken() {
  return token;
}
export async function loadStoredAuth() {
  try {
    const [savedToken, savedUrl] = await Promise.all([
      SecureStore.getItemAsync('chitra_token'),
      SecureStore.getItemAsync('chitra_api_url'),
    ]);
    if (savedUrl) baseUrl = savedUrl;
    if (savedToken) token = savedToken;
    return !!savedToken;
  } catch { return false; }
}
export async function saveAuth(t: string | null, url?: string) {
  token = t;
  try {
    if (t) await SecureStore.setItemAsync('chitra_token', t);
    else await SecureStore.deleteItemAsync('chitra_token');
    if (url) {
      baseUrl = url.replace(/\/$/, '');
      await SecureStore.setItemAsync('chitra_api_url', baseUrl);
    }
  } catch {}
}

export class ApiError extends Error {
  status: number;
  constructor(message: string, status: number) { super(message); this.status = status; }
}

export async function api<T = any>(
  path: string,
  options: { method?: string; body?: any; formData?: FormData } = {}
): Promise<T> {
  const headers: Record<string, string> = {};
  if (token) headers.Authorization = `Bearer ${token}`;
  let body: any = options.body;
  if (options.formData) body = options.formData;
  else if (body !== undefined) headers['Content-Type'] = 'application/json';

  let res: Response;
  try {
    res = await fetch(`${baseUrl}${path}`, {
      method: options.method || (body !== undefined ? 'POST' : 'GET'),
      headers,
      body: body !== undefined ? (options.formData ? body : JSON.stringify(body)) : undefined,
    });
  } catch {
    throw new ApiError(`Cannot reach Chitra server at ${baseUrl}. Check Settings → Server URL.`, 0);
  }
  let data: any = null;
  try { data = await res.json(); } catch {}
  if (!res.ok) throw new ApiError(data?.error || `Request failed (${res.status})`, res.status);
  return data as T;
}

export function wsUrl() {
  return baseUrl.replace(/^http/, 'ws') + '/ws?token=' + encodeURIComponent(token || '');
}

export function timeAgo(iso?: string | null): string {
  if (!iso) return '';
  const diff = Math.max(0, Date.now() - new Date(iso).getTime());
  const m = Math.floor(diff / 60000);
  if (m < 1) return 'now';
  if (m < 60) return `${m}m`;
  const h = Math.floor(m / 60);
  if (h < 24) return `${h}h`;
  const d = Math.floor(h / 24);
  if (d < 7) return `${d}d`;
  return new Date(iso).toLocaleDateString();
}

export function mediaUrl(path?: string): string | undefined {
  if (!path) return undefined;
  if (/^https?:\/\/|^data:|^content:\/\/|^file:\/\//.test(path)) return path;
  return `${baseUrl}${path.startsWith('/') ? '' : '/'}${path}`;
}
