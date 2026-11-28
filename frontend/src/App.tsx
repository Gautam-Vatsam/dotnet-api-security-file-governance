import { useEffect, useState } from 'react';
import { Activity, AlertTriangle, ArrowDownToLine, ArrowUpRight, BadgeCheck, CheckCircle2, Clock3, FileArchive, FileImage, FileText, Fingerprint, HardDrive, LockKeyhole, LogOut, RefreshCw, Shield, ShieldCheck, Trash2, UploadCloud, XCircle } from 'lucide-react';
import { api, AuditItem, downloadFile, FileItem, logoutDemo, startDemoSession, uploadFile } from './api';

const formatSize = (value: number) => value < 1024 * 1024
  ? (value / 1024).toFixed(1) + ' KB'
  : (value / (1024 * 1024)).toFixed(2) + ' MB';
const formatDate = (value: string) => new Date(value).toLocaleString();
const initials = (name: string) => name.split(' ').map(part => part[0]).join('').slice(0, 2).toUpperCase();

function FileIcon({ extension }: { extension: string }) {
  if (extension === '.png' || extension === '.jpg' || extension === '.jpeg') return <FileImage size={19} />;
  if (extension === '.docx') return <FileArchive size={19} />;
  return <FileText size={19} />;
}

export default function App() {
  const [authenticated, setAuthenticated] = useState(false);
  const [files, setFiles] = useState<FileItem[]>([]);
  const [audit, setAudit] = useState<AuditItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [uploading, setUploading] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [selectedFile, setSelectedFile] = useState<File | null>(null);

  async function refresh() {
    setError('');
    try {
      const current = await api<{ authenticated: boolean }>('/api/demo/me');
      setAuthenticated(current.authenticated);
      if (!current.authenticated) {
        setFiles([]); setAudit([]);
        return;
      }
      const [fileList, auditList] = await Promise.all([
        api<FileItem[]>('/api/files'),
        api<AuditItem[]>('/api/files/audit')
      ]);
      setFiles(fileList);
      setAudit(auditList);
    } catch (err) {
      setAuthenticated(false);
      setError(err instanceof Error ? err.message : 'Unable to load workspace.');
    } finally { setLoading(false); }
  }

  useEffect(() => { void refresh(); }, []);

  async function handleStart() {
    setLoading(true); setError('');
    try {
      await startDemoSession();
      setAuthenticated(true);
      await refresh();
      setNotice('Local demonstration session started. This route is available only in Development.');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Unable to start demo session.');
    } finally { setLoading(false); }
  }

  async function handleLogout() {
    try { await logoutDemo(); } catch { /* Session may already be expired. */ }
    setAuthenticated(false); setFiles([]); setAudit([]);
    setNotice('Local demo session ended.');
  }

  async function handleUpload(event: React.FormEvent) {
    event.preventDefault();
    if (!selectedFile) { setError('Choose a file first.'); return; }
    setUploading(true); setError(''); setNotice('');
    try {
      const saved = await uploadFile(selectedFile);
      setFiles(current => [saved, ...current]);
      setSelectedFile(null);
      const input = document.getElementById('file-picker') as HTMLInputElement | null;
      if (input) input.value = '';
      setNotice('File uploaded and signature validated.');
      await refresh();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Upload failed.');
    } finally { setUploading(false); }
  }

  async function handleDownload(file: FileItem) {
    setError('');
    try {
      await downloadFile(file);
      setNotice('Secure download started.');
      await refresh();
    } catch (err) { setError(err instanceof Error ? err.message : 'Download failed.'); }
  }

  if (loading) return <div className="loading"><div className="spinner" />Loading security console…</div>;

  return <div className="app-shell">
    <aside className="sidebar">
      <div className="brand"><div className="brand-icon"><Shield size={21} /></div><div><strong>Sentinel<span>.</span></strong><small>API SECURITY CONSOLE</small></div></div>
      <div className="nav-label">SECURITY OPERATIONS</div>
      <div className="nav-item active"><Activity size={17} /> File governance</div>
      <div className="nav-item"><LockKeyhole size={17} /> Middleware pipeline</div>
      <div className="nav-item"><Clock3 size={17} /> Audit activity</div>
      <div className="sidebar-bottom">
        <div className="security-note"><ShieldCheck size={18} /><div><strong>Private by default</strong><small>Files are outside wwwroot and require an authenticated owner.</small></div></div>
        <div className="profile">
          <div className="avatar">DU</div><div className="profile-text"><strong>Demo User</strong><small>{authenticated ? 'Development session' : 'Not signed in'}</small></div>
          {authenticated && <button className="icon-button" title="Sign out" onClick={handleLogout}><LogOut size={16} /></button>}
        </div>
      </div>
    </aside>

    <main className="main">
      <header className="topbar">
        <div><span className="crumb">Workspace</span><span className="slash">/</span><strong>File governance</strong></div>
        <div className="top-right"><span className="env-pill"><i /> LOCAL DEMO</span><button className="icon-button" onClick={() => void refresh()} title="Refresh"><RefreshCw size={17} /></button></div>
      </header>

      <div className="content">
        <section className="hero">
          <div className="hero-copy"><div className="overline">SECURITY & COMPLIANCE</div><h1>Protect every<br /><em>request.</em></h1><p>Secure API boundaries, validate uploaded content and keep sensitive files behind ownership-aware access controls.</p>
            <div className="hero-tags"><span><CheckCircle2 size={14} /> Request safeguards</span><span><CheckCircle2 size={14} /> File signature checks</span><span><CheckCircle2 size={14} /> Private storage</span></div>
          </div>
          <div className="hero-visual"><div className="shield-glow"><ShieldCheck size={76} strokeWidth={1.3} /></div><div className="orbit orbit-one" /><div className="orbit orbit-two" /><div className="floating-chip chip-a"><LockKeyhole size={14} /> AUTHORIZED</div><div className="floating-chip chip-b"><BadgeCheck size={14} /> VALIDATED</div></div>
        </section>

        <div className="section-head"><div><div className="overline">WORKSPACE</div><h2>File vault</h2><p>Inspect uploads and access activity for the current demo identity.</p></div>
          {authenticated ? <button className="outline-button" onClick={() => void refresh()}><RefreshCw size={15} /> Refresh data</button> : <button className="main-button" onClick={handleStart}>Start local demo session <ArrowUpRight size={16} /></button>}
        </div>

        {error && <div className="alert error"><AlertTriangle size={17} /><span>{error}</span><button onClick={() => setError('')}><XCircle size={16} /></button></div>}
        {notice && <div className="alert success"><CheckCircle2 size={17} /><span>{notice}</span><button onClick={() => setNotice('')}><XCircle size={16} /></button></div>}

        {!authenticated ? <div className="signed-out">
          <div className="signed-icon"><LockKeyhole size={28} /></div><h3>Sign in to the local demo</h3>
          <p>The development-only session enables the protected upload, list, download and audit endpoints. It is not available in production.</p>
          <button className="main-button" disabled={loading} onClick={handleStart}>Start demo session <ArrowUpRight size={16} /></button>
          <small>HttpOnly cookie · CSRF token in memory · no browser token storage</small>
        </div> : <>
          <div className="stats">
            <Stat icon={HardDrive} label="Stored files" value={files.length.toString()} tone="blue" />
            <Stat icon={ShieldCheck} label="Validation policy" value="4 formats" tone="green" />
            <Stat icon={Activity} label="Audit events" value={audit.length.toString()} tone="violet" />
          </div>

          <div className="workspace-grid">
            <section className="panel upload-panel">
              <div className="panel-title"><div><span className="panel-index">01</span><div><h3>Secure upload</h3><small>Signature and content validation before storage</small></div></div><span className="tag">MAX 20 MB</span></div>
              <form onSubmit={handleUpload}>
                <label className="drop-zone" htmlFor="file-picker">
                  <div className="upload-icon"><UploadCloud size={25} /></div>
                  <strong>{selectedFile ? selectedFile.name : 'Choose a file to upload'}</strong>
                  <span>{selectedFile ? formatSize(selectedFile.size) : 'PDF, PNG, JPG or DOCX · Up to 20 MB'}</span>
                  <input id="file-picker" type="file" accept=".pdf,.png,.jpg,.jpeg,.docx,application/pdf,image/png,image/jpeg,application/vnd.openxmlformats-officedocument.wordprocessingml.document" onChange={event => setSelectedFile(event.target.files?.[0] ?? null)} />
                  <span className="browse">Browse files</span>
                </label>
                <div className="validation-steps"><div><CheckCircle2 size={15} /><span>Extension allowlist</span></div><div><CheckCircle2 size={15} /><span>MIME and magic bytes</span></div><div><CheckCircle2 size={15} /><span>Private generated storage key</span></div></div>
                <button className="main-button upload-submit" type="submit" disabled={!selectedFile || uploading}>{uploading ? 'Validating & uploading…' : 'Validate and upload'} <ArrowUpRight size={16} /></button>
              </form>
              <div className="hint"><LockKeyhole size={14} /> Accepted files are stored outside the public web root.</div>
            </section>

            <section className="panel file-panel">
              <div className="panel-title"><div><span className="panel-index">02</span><div><h3>Private files</h3><small>Your uploaded documents</small></div></div><span className="count">{files.length} files</span></div>
              <div className="file-list">
                {files.map(file => <div className="file-row" key={file.id}>
                  <div className="file-type"><FileIcon extension={file.extension} /></div>
                  <div className="file-meta"><strong title={file.originalFileName}>{file.originalFileName}</strong><small>{formatSize(file.sizeBytes)} · {file.extension.toUpperCase().replace('.', '')} · {formatDate(file.uploadedAtUtc)}</small><small className="hash">SHA-256 {file.sha256.slice(0, 18)}…</small></div>
                  <button className="download" title="Download securely" onClick={() => void handleDownload(file)}><ArrowDownToLine size={17} /></button>
                </div>)}
                {!files.length && <div className="empty"><FileText size={25} /><strong>No files yet</strong><span>Validated uploads will appear here.</span></div>}
              </div>
              <div className="file-footer"><span><LockKeyhole size={13} /> Owner-scoped access</span><span>Stored privately</span></div>
            </section>
          </div>

          <section className="panel audit-panel">
            <div className="panel-title"><div><span className="panel-index">03</span><div><h3>Security audit trail</h3><small>Recent file access events for this identity</small></div></div><span className="tag">LATEST 50</span></div>
            <div className="audit-list">
              {audit.map(event => <div className="audit-row" key={event.id}><div className={'audit-icon ' + (event.eventType === 'FileUploaded' ? 'uploaded' : event.eventType === 'FileDownloaded' ? 'downloaded' : 'deleted')}><Activity size={15} /></div><div className="audit-description"><strong>{event.eventType}</strong><small>{event.fileId ?? 'Workspace'} · Correlation {event.correlationId ?? 'not available'}</small></div><time>{formatDate(event.occurredAtUtc)}</time></div>)}
              {!audit.length && <div className="empty audit-empty">No audit events recorded yet.</div>}
            </div>
          </section>
        </>}
        <footer className="footer"><span>Sentinel API Security · Portfolio demonstration</span><span>Request trace · private storage · policy-based access</span></footer>
      </div>
    </main>
  </div>;
}

function Stat({ icon: Icon, label, value, tone }: { icon: typeof Activity; label: string; value: string; tone: string }) {
  return <div className="stat"><div className={'stat-icon ' + tone}><Icon size={18} /></div><div><span>{label}</span><strong>{value}</strong></div></div>;
}