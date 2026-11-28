let csrfToken: string | null = null;

export type FileItem = {
  id: string;
  originalFileName: string;
  extension: string;
  contentType: string;
  sizeBytes: number;
  sha256: string;
  uploadedAtUtc: string;
};

export type AuditItem = {
  id: number;
  eventType: string;
  fileId: string | null;
  correlationId: string | null;
  occurredAtUtc: string;
  details: string | null;
};

async function ensureCsrf(): Promise<void> {
  if (csrfToken) return;
  const response = await fetch('/api/security/csrf', { credentials: 'include' });
  if (!response.ok) throw new Error('Unable to obtain the anti-forgery token.');
  const value = await response.json() as { requestToken: string };
  csrfToken = value.requestToken;
}

export async function api<T>(path: string, init: RequestInit = {}): Promise<T> {
  const method = (init.method ?? 'GET').toUpperCase();
  const headers = new Headers(init.headers);
  if (['POST', 'PUT', 'PATCH', 'DELETE'].includes(method)) {
    await ensureCsrf();
    headers.set('X-CSRF-TOKEN', csrfToken!);
  }
  const response = await fetch(path, { ...init, method, headers, credentials: 'include' });
  if (response.status === 401) throw new Error('Demo session is not active. Start a local demo session.');
  if (response.status === 403) throw new Error('Your current identity does not have permission for this action.');
  if (response.status === 204) return undefined as T;
  const result = await response.json().catch(() => ({})) as { title?: string; detail?: string; error?: string };
  if (!response.ok) throw new Error(result.detail ?? result.error ?? result.title ?? 'Request failed.');
  return result as T;
}

export async function startDemoSession(): Promise<void> {
  await ensureCsrf();
  await api('/api/demo/session', { method: 'POST' });
}

export async function logoutDemo(): Promise<void> {
  await api('/api/demo/logout', { method: 'POST' });
  csrfToken = null;
}

export async function uploadFile(file: File): Promise<FileItem> {
  await ensureCsrf();
  const form = new FormData();
  form.append('file', file);
  const response = await fetch('/api/files', {
    method: 'POST',
    body: form,
    credentials: 'include',
    headers: { 'X-CSRF-TOKEN': csrfToken! }
  });
  if (response.status === 401) throw new Error('Start a local demo session first.');
  const result = await response.json().catch(() => ({})) as FileItem & { detail?: string; title?: string; error?: string };
  if (!response.ok) throw new Error(result.detail ?? result.error ?? result.title ?? 'Upload failed.');
  return result;
}

export async function downloadFile(file: FileItem): Promise<void> {
  const response = await fetch('/api/files/' + file.id + '/download', { credentials: 'include' });
  if (!response.ok) throw new Error(response.status === 401 ? 'Demo session expired.' : 'Download failed.');
  const blob = await response.blob();
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement('a');
  anchor.href = url;
  anchor.download = file.originalFileName;
  document.body.appendChild(anchor);
  anchor.click();
  anchor.remove();
  URL.revokeObjectURL(url);
}