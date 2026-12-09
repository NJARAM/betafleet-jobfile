import { useMemo, useState } from 'react';
import { api, useAction, useApi } from '../api';
import { ErrorLine, Loading, Modal, PageTop, Pill, Tabs, useToast } from '../ui';
import { ROLE_LABEL, useSession } from '../session';
import { UsersPanel } from './Users';

type Field = {
  name: string; label: string; type: 'text' | 'int' | 'decimal' | 'bool' | 'date' | 'ref'; ref?: string; required: boolean;
  isKey: boolean; generated: boolean; readOnly: boolean; maxLength?: number; options?: string[];
};
type Table = { name: string; label: string; canEdit: boolean; fields: Field[] };
type Row = Record<string, unknown>;
type Opt = { value: string | number; label: string; active: boolean };

type Roles = { modules: string[]; roles: { role: string; levels: string[] }[] };

/** The prototype's Masters module: trucks, trailers, drivers, customers, users, roles & permissions. */
export default function Masters() {
  const q = useApi<Table[]>('/master');
  const { user } = useSession();
  const [tab, setTab] = useState('vehicles');
  return (
    <>
      <PageTop crumb="Administration" title="Masters" sub="Trucks, trailers, drivers, customers, users and roles & permissions." />
      <Loading q={q}>{tables => {
        const tabs: [string, string][] = [...tables.map(t => [t.name, t.label] as [string, string]), ...(user!.role === 'admin' ? [['users', 'Users'] as [string, string]] : []), ['roles', 'Roles & permissions']];
        const t = tables.find(x => x.name === tab);
        return <>
          <Tabs value={tab} onChange={setTab} tabs={tabs} />
          <div className="tabbody">{t ? <TableView key={t.name} t={t} /> : tab === 'users' ? <UsersPanel /> : <RolesMatrix />}</div>
        </>;
      }}</Loading>
    </>
  );
}

function RolesMatrix() {
  const q = useApi<Roles>('/master/roles');
  const kind: Record<string, string> = { Approve: 'p-ok', Edit: 'p-info', View: 'p-gray', None: 'p-gray' };
  return <section className="card tight">
    <div className="card-h"><div><h2>Roles & permissions</h2><div className="muted small">Access each role has per module, as the API enforces it.</div></div></div>
    <Loading q={q}>{r => <div className="scroll"><table style={{ minWidth: 980 }}>
      <thead><tr><th>Role</th>{r.modules.map(m => <th key={m} className="small">{m}</th>)}</tr></thead>
      <tbody>{r.roles.map(x => <tr key={x.role}><td><b>{ROLE_LABEL[x.role] ?? x.role}</b></td>
        {x.levels.map((l, i) => <td key={i}>{l === 'None' ? <span className="muted small">—</span> : <Pill s={l} kind={kind[l]} />}</td>)}</tr>)}</tbody>
    </table></div>}</Loading>
  </section>;
}

/** Loads the dropdown options of every table this one references, so foreign keys show names, not ids. */
function useRefOptions(t: Table) {
  const refs = [...new Set(t.fields.filter(f => f.ref).map(f => f.ref!))];
  const results = refs.map(r => [r, useApi<Opt[]>(`/master/${r}/options`).data ?? []] as const);
  return Object.fromEntries(results) as Record<string, Opt[]>;
}

function TableView({ t }: { t: Table }) {
  const q = useApi<Row[]>(`/master/${t.name}`);
  const opts = useRefOptions(t);
  const [edit, setEdit] = useState<Row | 'new' | null>(null);
  const [search, setSearch] = useState('');
  const keyField = t.fields.find(f => f.isKey)!;
  // Show the key (unless it's an internal number), then the most useful columns; everything is in the edit form.
  const cols = useMemo(() => t.fields.filter(f => !(f.isKey && f.generated)).slice(0, 7), [t]);
  const show = (f: Field, v: unknown) => {
    if (v === null || v === undefined || v === '') return <span className="muted">—</span>;
    if (f.type === 'bool') return v ? <Pill s="Yes" kind="p-ok" /> : <span className="muted">No</span>;
    if (f.ref) return opts[f.ref]?.find(o => String(o.value) === String(v))?.label ?? String(v);
    if (f.type === 'decimal') return Number(v).toLocaleString('en-US', { maximumFractionDigits: 6 });
    return String(v);
  };
  return (
    <section className="card tight">
      <div className="card-h">
        <div><h2>{t.label}</h2></div>
        <div className="row">
          <input className="inp" style={{ width: 200 }} placeholder="Search" aria-label="Search" value={search} onChange={e => setSearch(e.target.value)} />
          {t.canEdit && <button className="btn pri" onClick={() => setEdit('new')}>+ Add</button>}
        </div>
      </div>
      {!t.canEdit && <p className="muted small" style={{ margin: '12px 20px 0' }}>Read only for your role.</p>}
      <Loading q={q}>{rows => {
        const s = search.trim().toLowerCase();
        const list = s ? rows.filter(r => t.fields.some(f => String(f.ref ? show(f, r[f.name]) : r[f.name] ?? '').toLowerCase().includes(s))) : rows;
        return <div className="scroll"><table style={{ minWidth: 720 }}>
          <thead><tr>{cols.map(c => <th key={c.name} className={c.type === 'int' || c.type === 'decimal' ? 'r' : ''}>{c.label}</th>)}</tr></thead>
          <tbody>
            {list.map(r => <tr key={String(r[keyField.name])} className={t.canEdit ? 'click' : ''} onClick={() => t.canEdit && setEdit(r)}
              style={r.active === false ? { opacity: .55 } : undefined}>
              {cols.map(c => <td key={c.name} className={c.type === 'int' || c.type === 'decimal' ? 'r num' : c.isKey ? 'mono small' : ''} style={c.isKey ? { whiteSpace: 'nowrap' } : undefined}>{show(c, r[c.name])}</td>)}
            </tr>)}
            {list.length === 0 && <tr><td colSpan={cols.length} className="empty">{rows.length ? 'No matches.' : 'Nothing set up yet.'}</td></tr>}
          </tbody>
        </table></div>;
      }}</Loading>
      {edit && <EditModal t={t} row={edit === 'new' ? null : edit} opts={opts} onClose={() => setEdit(null)} />}
    </section>
  );
}

function EditModal({ t, row, opts, onClose }: { t: Table; row: Row | null; opts: Record<string, Opt[]>; onClose: () => void }) {
  const toast = useToast();
  const keyField = t.fields.find(f => f.isKey)!;
  const [v, setV] = useState<Row>(() => row ? { ...row } : Object.fromEntries(t.fields.map(f => [f.name, f.type === 'bool' ? f.name === 'active' : f.ref || f.type === 'date' ? null : f.type === 'text' ? '' : 0])));
  const id = row ? String(row[keyField.name]) : null;
  const save = useAction(() => row ? api(`/master/${t.name}/${encodeURIComponent(id!)}`, { method: 'PUT', body: v }) : api(`/master/${t.name}`, { body: v }),
    () => { toast(`${t.label}: ${row ? 'saved' : 'added'}`); onClose(); });
  const del = useAction(() => api(`/master/${t.name}/${encodeURIComponent(id!)}`, { method: 'DELETE' }), () => { toast(`${t.label}: deleted`); onClose(); });

  const input = (f: Field) => {
    const val = v[f.name];
    const set = (x: unknown) => setV({ ...v, [f.name]: x });
    const locked = f.readOnly || (f.isKey && (!!row || f.generated));
    if (locked) return <span className="inp" style={{ display: 'flex', alignItems: 'center', background: 'var(--gray-bg)' }}>{f.ref ? opts[f.ref]?.find(o => String(o.value) === String(val))?.label : String(val ?? (f.generated ? 'Assigned on save' : ''))}</span>;
    if (f.type === 'bool') return <input type="checkbox" checked={!!val} onChange={e => set(e.target.checked)} style={{ width: 20, height: 20 }} />;
    if (f.ref) return <select className="inp" value={val === null || val === undefined ? '' : String(val)} onChange={e => {
      const o = opts[f.ref!]?.find(x => String(x.value) === e.target.value);
      set(e.target.value === '' ? null : typeof o?.value === 'number' ? Number(e.target.value) : e.target.value);
    }}>
      <option value="">{f.required ? 'Pick…' : '— none —'}</option>
      {(opts[f.ref] ?? []).filter(o => o.active || String(o.value) === String(val)).map(o => <option key={String(o.value)} value={String(o.value)}>{o.label}</option>)}
    </select>;
    if (f.options) return <select className="inp" value={String(val ?? '')} onChange={e => set(e.target.value)}>
      {!f.required && <option value="">— none —</option>}{f.options.map(o => <option key={o}>{o}</option>)}</select>;
    if (f.type === 'int' || f.type === 'decimal') return <input className="inp num" inputMode="decimal" value={val === null || val === undefined ? '' : String(val)}
      onChange={e => set(e.target.value === '' ? null : f.type === 'int' ? parseInt(e.target.value) || 0 : e.target.value)} onBlur={e => f.type === 'decimal' && set(e.target.value === '' ? null : parseFloat(e.target.value) || 0)} />;
    if (f.type === 'date') return <input className="inp" type="date" value={String(val ?? '')} onChange={e => set(e.target.value || null)} />;
    return <input className="inp" maxLength={f.maxLength} value={String(val ?? '')} onChange={e => set(e.target.value)} />;
  };

  return (
    <Modal title={row ? `Edit ${t.label.toLowerCase()}` : `Add to ${t.label.toLowerCase()}`} onClose={onClose}>
      <div className="fgrid">
        {t.fields.filter(f => !(f.generated && !row)).map(f => <label key={f.name} className="fl" style={f.type === 'bool' ? { flexDirection: 'row', alignItems: 'center', gap: 10 } : undefined}>
          {f.type === 'bool' && input(f)}
          <span>{f.label}{f.required && !f.readOnly && <span style={{ color: 'var(--bad)' }}> *</span>}{f.readOnly && <span className="muted"> (system)</span>}</span>
          {f.type !== 'bool' && input(f)}
        </label>)}
      </div>
      {row && 'active' in row && <p className="muted small" style={{ margin: 0 }}>Records in use can't be deleted. Untick Active to hide them from new work.</p>}
      <ErrorLine error={save.error ?? del.error} />
      <div className="actions">
        {row && <button className="btn bad" style={{ marginRight: 'auto' }} disabled={del.isPending} onClick={() => { if (confirm('Delete this record? This cannot be undone.')) del.mutate(); }}>Delete</button>}
        <button className="btn" onClick={onClose}>Cancel</button>
        <button className="btn pri" disabled={save.isPending} onClick={() => save.mutate()}>{row ? 'Save' : 'Add'}</button>
      </div>
    </Modal>
  );
}
