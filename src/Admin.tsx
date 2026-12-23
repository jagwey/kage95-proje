import { useEffect, useState, type ChangeEvent, type FormEvent } from 'react'
import { Ban, BookOpen, CheckCircle2, ClipboardList, History, Megaphone, Plus, Shield, Trash2, Upload, Users, VolumeX, XCircle } from 'lucide-react'
import {
  api,
  errorText,
  formatDate,
  isStaff,
  roleLabel,
  uploadImage,
  type AdminStats,
  type AdminUser,
  type AuditLog,
  type ChapterSummary,
  type RoleApplication,
  type SiteAnnouncement,
  type User,
  type UserRole,
} from './api'
import type { Manga } from './data'

type AdminTab = 'users' | 'applications' | 'mangas' | 'chapters' | 'announcements' | 'audit'

const emptyMangaForm = {
  title: '',
  japaneseTitle: '',
  author: '',
  genresText: 'Aksiyon, Dram',
  summary: '',
  cover: 'covers/wind-breaker.png',
  status: 'Devam Ediyor',
  rating: '9.0',
  chapters: '1',
  year: String(new Date().getFullYear()),
  views: '0',
  accent: '#68c58a',
}

export function Admin({
  user,
  mangas,
  onCatalogChanged,
  onAnnouncementsChanged,
}: {
  user: User
  mangas: Manga[]
  onCatalogChanged: () => Promise<void>
  onAnnouncementsChanged?: () => void
}) {
  const isFullAdmin = user.role === 'admin'
  const isStaffUser = isStaff(user)
  const [tab, setTab] = useState<AdminTab>(isStaffUser ? 'users' : 'mangas')
  const [stats, setStats] = useState<AdminStats | null>(null)
  const [users, setUsers] = useState<AdminUser[]>([])
  const [applications, setApplications] = useState<RoleApplication[]>([])
  const [reviewNotes, setReviewNotes] = useState<Record<number, string>>({})
  const [auditLogs, setAuditLogs] = useState<AuditLog[]>([])
  const [roleDrafts, setRoleDrafts] = useState<Record<number, UserRole>>({})
  const [pointsDrafts, setPointsDrafts] = useState<Record<number, { amount: string; note: string }>>({})

  const [editingMangaId, setEditingMangaId] = useState<number | null>(null)
  const [mangaForm, setMangaForm] = useState(emptyMangaForm)

  const [chapterMangaId, setChapterMangaId] = useState<number>(mangas[0]?.id ?? 0)
  const [chapters, setChapters] = useState<ChapterSummary[]>([])
  const [chapterNum, setChapterNum] = useState('2')
  const [chapterTitle, setChapterTitle] = useState('')
  const [pageUrlsText, setPageUrlsText] = useState('')

  const [announcements, setAnnouncements] = useState<SiteAnnouncement[]>([])
  const [annTitle, setAnnTitle] = useState('')
  const [annBody, setAnnBody] = useState('')
  const [annVariant, setAnnVariant] = useState<'info' | 'warning' | 'promo'>('info')

  const [busy, setBusy] = useState(false)
  const [uploading, setUploading] = useState(false)
  const [message, setMessage] = useState('')
  const [error, setError] = useState('')

  async function loadStats() {
    setStats(await api<AdminStats>('/admin/stats'))
  }

  async function loadUsers() {
    const list = await api<AdminUser[]>('/admin/users')
    setUsers(list)
    const drafts: Record<number, UserRole> = {}
    list.forEach((u) => { drafts[u.id] = u.role })
    setRoleDrafts(drafts)
  }

  async function loadAudit() {
    setAuditLogs(await api<AuditLog[]>('/admin/audit-logs'))
  }

  async function loadAnnouncements() {
    setAnnouncements(await api<SiteAnnouncement[]>('/announcements'))
    onAnnouncementsChanged?.()
  }

  async function loadApplications() {
    if (!isFullAdmin) return
    setApplications(await api<RoleApplication[]>('/admin/applications'))
  }

  async function loadChapters(mangaId: number) {
    if (!mangaId) { setChapters([]); return }
    setChapters(await api<ChapterSummary[]>(`/mangas/${mangaId}/chapters`))
  }

  useEffect(() => {
    if (isStaffUser) {
      void loadStats().catch((e) => setError(errorText(e)))
      void loadUsers().catch((e) => setError(errorText(e)))
      void loadAudit().catch((e) => setError(errorText(e)))
      void loadAnnouncements().catch((e) => setError(errorText(e)))
    }
    if (isFullAdmin) {
      void loadApplications().catch((e) => setError(errorText(e)))
    }
  }, [isStaffUser, isFullAdmin])

  useEffect(() => {
    if (!chapterMangaId && mangas.length > 0) setChapterMangaId(mangas[0].id)
  }, [mangas, chapterMangaId])

  useEffect(() => {
    if (chapterMangaId) void loadChapters(chapterMangaId).catch((e) => setError(errorText(e)))
  }, [chapterMangaId])

  async function run(action: () => Promise<void>, successText?: string) {
    setBusy(true)
    setError('')
    setMessage('')
    try {
      await action()
      if (successText) setMessage(successText)
      if (isStaffUser) {
        await Promise.all([loadStats(), loadAudit()])
      }
    } catch (err) {
      setError(errorText(err))
    } finally {
      setBusy(false)
    }
  }

  function startEditManga(manga: Manga) {
    setEditingMangaId(manga.id)
    setMangaForm({
      title: manga.title,
      japaneseTitle: manga.japaneseTitle,
      author: manga.author,
      genresText: manga.genres.join(', '),
      summary: manga.summary,
      cover: manga.cover,
      status: manga.status,
      rating: String(manga.rating),
      chapters: String(manga.chapters),
      year: String(manga.year),
      views: manga.views,
      accent: manga.accent,
    })
  }

  function resetMangaForm() {
    setEditingMangaId(null)
    setMangaForm(emptyMangaForm)
  }

  async function handleSaveManga(event: FormEvent) {
    event.preventDefault()
    const payload = {
      title: mangaForm.title,
      japaneseTitle: mangaForm.japaneseTitle || mangaForm.title,
      author: mangaForm.author,
      genres: mangaForm.genresText.split(',').map((s) => s.trim()).filter(Boolean),
      summary: mangaForm.summary,
      cover: mangaForm.cover,
      status: mangaForm.status,
      rating: Number(mangaForm.rating) || 8.5,
      chapters: Number(mangaForm.chapters) || 1,
      year: Number(mangaForm.year) || new Date().getFullYear(),
      views: mangaForm.views || '0',
      accent: mangaForm.accent || '#68c58a',
    }
    await run(async () => {
      if (editingMangaId) {
        await api(`/admin/mangas/${editingMangaId}`, 'PUT', payload)
      } else {
        await api('/admin/mangas', 'POST', payload)
      }
      resetMangaForm()
      await onCatalogChanged()
    }, editingMangaId ? 'Manga güncellendi.' : 'Yeni manga eklendi.')
  }

  async function handleCoverUpload(event: ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0]
    if (!file) return
    setUploading(true)
    setError('')
    try {
      const url = await uploadImage('/admin/upload', file)
      setMangaForm((prev) => ({ ...prev, cover: url }))
      setMessage('Kapak görseli yüklendi.')
    } catch (err) {
      setError(errorText(err))
    } finally {
      setUploading(false)
      event.target.value = ''
    }
  }

  async function handlePageFilesUpload(event: ChangeEvent<HTMLInputElement>) {
    const files = Array.from(event.target.files ?? [])
    if (files.length === 0) return
    setUploading(true)
    setError('')
    try {
      const urls: string[] = []
      for (const file of files) urls.push(await uploadImage('/admin/upload', file))
      setPageUrlsText((prev) => [prev.trim(), ...urls].filter(Boolean).join('\n'))
      setMessage(`${urls.length} sayfa görseli yüklendi.`)
    } catch (err) {
      setError(errorText(err))
    } finally {
      setUploading(false)
      event.target.value = ''
    }
  }

  async function handleCreateChapter(event: FormEvent) {
    event.preventDefault()
    if (!chapterMangaId) return
    const urls = pageUrlsText.split(/\r?\n/).map((u) => u.trim()).filter(Boolean)
    await run(async () => {
      await api(`/admin/mangas/${chapterMangaId}/chapters`, 'POST', {
        chapterNumber: Number(chapterNum),
        title: chapterTitle.trim() || `${chapterNum}. Bölüm`,
        pageUrls: urls,
      })
      setChapterTitle('')
      setPageUrlsText('')
      setChapterNum(String((Number(chapterNum) || 0) + 1))
      await loadChapters(chapterMangaId)
      await onCatalogChanged()
    }, 'Yeni bölüm yayınlandı ve takipçilere bildirim gönderildi.')
  }

  async function handleSaveRole(targetId: number) {
    const role = roleDrafts[targetId]
    if (!role) return
    await run(async () => {
      await api(`/admin/users/${targetId}/role`, 'PATCH', { role })
      await loadUsers()
    }, 'Kullanıcı rolü güncellendi.')
  }

  async function handleModerate(target: AdminUser, action: 'ban' | 'unban' | 'mute' | 'unmute') {
    let hours: number | undefined
    let reason: string | undefined
    if (action === 'ban' || action === 'mute') {
      const hStr = window.prompt(`@${target.username} için süre (saat):`, action === 'ban' ? '168' : '24')
      if (hStr === null) return
      hours = Math.max(1, Number(hStr) || 24)
      const rStr = window.prompt('Sebep (isteğe bağlı):', '')
      if (rStr === null) return
      reason = rStr.trim() || undefined
    }
    await run(async () => {
      await api(`/admin/users/${target.id}/moderate`, 'POST', { action, hours, reason })
      await loadUsers()
    }, `@${target.username} için "${action}" işlemi uygulandı.`)
  }

  async function handleAdjustPoints(targetId: number) {
    const draft = pointsDrafts[targetId]
    const amount = Number(draft?.amount ?? 0)
    if (!amount) {
      setError('Sıfırdan farklı bir puan değeri gir (ör. 50 veya -20).')
      return
    }
    await run(async () => {
      await api(`/admin/users/${targetId}/points`, 'POST', {
        points: amount,
        note: draft?.note?.trim() || null,
      })
      setPointsDrafts((prev) => ({ ...prev, [targetId]: { amount: '', note: '' } }))
      await loadUsers()
    }, 'Kullanıcı puanı güncellendi.')
  }

  const nowMs = Date.now()
  const pendingAppsCount = applications.filter((a) => a.status === 'pending').length

  async function handleReviewApplication(app: RoleApplication, decision: 'approve' | 'reject') {
    const note = (reviewNotes[app.id] ?? '').trim() || null
    await run(async () => {
      await api<RoleApplication>(`/admin/applications/${app.id}/review`, 'POST', { decision, note })
      setReviewNotes((prev) => ({ ...prev, [app.id]: '' }))
      await Promise.all([loadApplications(), loadUsers()])
    }, decision === 'approve'
      ? `@${app.username} kullanıcısının başvurusu onaylandı.`
      : `@${app.username} kullanıcısının başvurusu reddedildi.`)
  }

  return (
    <section className="stack">
      <div className="heading">
        <div>
          <p className="label">{isFullAdmin ? 'TAM YETKİLİ YÖNETİM' : isStaffUser ? 'MODERATÖR PANELİ' : 'YAZAR PANELİ'}</p>
          <h2 className="inline-title"><Shield size={26} /> {isFullAdmin ? 'Admin Paneli' : isStaffUser ? 'Mod Paneli' : 'Yazar Paneli'}</h2>
        </div>
        <div className="filters">
          {isStaffUser && (
            <button className={tab === 'users' ? 'selected' : ''} onClick={() => setTab('users')}>
              <Users size={14} /> Kullanıcılar & Moderasyon
            </button>
          )}
          {isFullAdmin && (
            <button className={tab === 'applications' ? 'selected' : ''} onClick={() => setTab('applications')}>
              <ClipboardList size={14} /> Başvurular {pendingAppsCount > 0 ? `(${pendingAppsCount})` : ''}
            </button>
          )}
          <button className={tab === 'mangas' ? 'selected' : ''} onClick={() => setTab('mangas')}>
            <Plus size={14} /> Mangalar
          </button>
          <button className={tab === 'chapters' ? 'selected' : ''} onClick={() => setTab('chapters')}>
            <BookOpen size={14} /> Bölümler
          </button>
          {isStaffUser && (
            <button className={tab === 'announcements' ? 'selected' : ''} onClick={() => setTab('announcements')}>
              <Megaphone size={14} /> Duyurular ({announcements.filter((a) => a.isActive).length})
            </button>
          )}
          {isStaffUser && (
            <button className={tab === 'audit' ? 'selected' : ''} onClick={() => setTab('audit')}>
              <History size={14} /> Denetim Kaydı ({auditLogs.length})
            </button>
          )}
        </div>
      </div>

      {stats && (
        <div className="stats-grid">
          <div className="stat-box"><strong>{stats.users}</strong><span>Kullanıcı</span></div>
          <div className="stat-box"><strong>{stats.mangas}</strong><span>Manga</span></div>
          <div className="stat-box"><strong>{stats.chapters}</strong><span>Bölüm</span></div>
          <div className="stat-box"><strong>{stats.comments}</strong><span>Yorum</span></div>
          <div className="stat-box"><strong>{stats.ratings}</strong><span>Puan</span></div>
          <div className="stat-box"><strong>{stats.messages}</strong><span>Mesaj</span></div>
        </div>
      )}

      {error && <p role="alert" className="error">{error}</p>}
      {message && <p role="status" className="success-text">{message}</p>}

      {tab === 'users' && (
        <div className="community-panel stack">
          <div className="friend-row">
            <h3>{isFullAdmin ? 'Kullanıcılar, Yetki, Ban/Susturma & Puan' : 'Kullanıcı Moderasyonu'}</h3>
            <button className="secondary" disabled={busy} onClick={() => void run(loadUsers)}>Yenile</button>
          </div>
          <div className="admin-users-list">
            {users.map((u) => {
              const badge = roleLabel(u.role)
              const pDraft = pointsDrafts[u.id] ?? { amount: '', note: '' }
              const isBanned = !!u.bannedUntil && new Date(u.bannedUntil).getTime() > nowMs
              const isMuted = !!u.mutedUntil && new Date(u.mutedUntil).getTime() > nowMs
              const canModerate = u.id !== user.id && (isFullAdmin || u.role === 'user')

              return (
                <div key={u.id} className="admin-user-card">
                  <div className="friend-row">
                    <div>
                      <strong>@{u.username}</strong>{' '}
                      {badge && <span className={`role-badge role-${u.role}`}>{badge}</span>}
                      {isBanned && <span className="role-badge role-admin">BANLI</span>}
                      {isMuted && <span className="role-badge role-moderator">SUSTURULDU</span>}
                      <span className="muted"> · {u.firstName} {u.lastName} ({u.email})</span>
                      <div>
                        <small className="muted">
                          {u.title} · Sv. {u.level} · {u.totalPoints} puan · Katılım: {formatDate(u.createdAt)}
                          {isBanned && u.banReason ? ` · Ban sebebi: ${u.banReason}` : ''}
                        </small>
                      </div>
                    </div>
                    <div className="inline-form">
                      {canModerate && (
                        <>
                          <button className="secondary" disabled={busy}
                            onClick={() => void handleModerate(u, isMuted ? 'unmute' : 'mute')}>
                            <VolumeX size={13} /> {isMuted ? 'Susturmayı kaldır' : 'Sustur'}
                          </button>
                          <button className="danger-btn" disabled={busy}
                            onClick={() => void handleModerate(u, isBanned ? 'unban' : 'ban')}>
                            <Ban size={13} /> {isBanned ? 'Banı kaldır' : 'Banla'}
                          </button>
                        </>
                      )}
                      {isFullAdmin && u.id !== user.id && (
                        <button
                          className="danger-btn"
                          disabled={busy}
                          onClick={() => {
                            if (window.confirm(`@${u.username} kullanıcısını kalıcı olarak silmek istediğine emin misin?`)) {
                              void run(async () => {
                                await api(`/admin/users/${u.id}`, 'DELETE')
                                await loadUsers()
                              }, `@${u.username} silindi.`)
                            }
                          }}>
                          <Trash2 size={14} /> Sil
                        </button>
                      )}
                    </div>
                  </div>

                  {isFullAdmin && (
                    <div className="admin-user-actions">
                      <div className="inline-form">
                        <select
                          aria-label={`${u.username} rolü`}
                          value={roleDrafts[u.id] ?? u.role}
                          disabled={busy || u.id === user.id}
                          onChange={(e) => setRoleDrafts((prev) => ({ ...prev, [u.id]: e.target.value as UserRole }))}>
                          <option value="user">Üye (user)</option>
                          <option value="author">Yazar (author)</option>
                          <option value="moderator">Moderatör (moderator)</option>
                          <option value="admin">Admin (tam yetki)</option>
                        </select>
                        <button
                          className="primary"
                          disabled={busy || u.id === user.id || (roleDrafts[u.id] ?? u.role) === u.role}
                          onClick={() => void handleSaveRole(u.id)}>
                          Rolü kaydet
                        </button>
                      </div>

                      <div className="inline-form">
                        <input
                          type="number"
                          style={{ width: 95 }}
                          placeholder="+50 / -20"
                          value={pDraft.amount}
                          onChange={(e) => setPointsDrafts((prev) => ({ ...prev, [u.id]: { ...pDraft, amount: e.target.value } }))}
                        />
                        <input
                          style={{ width: 170 }}
                          placeholder="Not (isteğe bağlı)"
                          value={pDraft.note}
                          onChange={(e) => setPointsDrafts((prev) => ({ ...prev, [u.id]: { ...pDraft, note: e.target.value } }))}
                        />
                        <button className="secondary" disabled={busy || !pDraft.amount} onClick={() => void handleAdjustPoints(u.id)}>
                          Puan uygula
                        </button>
                      </div>
                    </div>
                  )}
                </div>
              )
            })}
          </div>
        </div>
      )}

      {tab === 'applications' && isFullAdmin && (
        <div className="community-panel stack">
          <div className="friend-row">
            <h3>Yazarlık & Moderatörlük Başvuruları ({applications.length})</h3>
            <button className="secondary" disabled={busy} onClick={() => void run(loadApplications)}>Yenile</button>
          </div>
          {applications.length === 0 ? (
            <p className="muted">Henüz gelen bir başvuru yok.</p>
          ) : (
            <div className="admin-users-list">
              {applications.map((app) => (
                <div key={app.id} className="admin-user-card">
                  <div className="friend-row">
                    <div className="inline-form">
                      <strong>@{app.username}</strong>
                      <span className="muted">({app.fullName})</span>
                      <span className={`role-badge role-${app.requestedRole}`}>
                        {app.requestedRole === 'author' ? 'YAZAR BAŞVURUSU' : 'MOD BAŞVURUSU'}
                      </span>
                      <span className={`status-pill status-${app.status}`}>
                        {app.status === 'pending' ? 'Bekliyor' : app.status === 'approved' ? 'Onaylandı' : 'Reddedildi'}
                      </span>
                    </div>
                    <small className="muted">{formatDate(app.createdAt)}</small>
                  </div>
                  <p>{app.message}</p>
                  {app.portfolioUrl && (
                    <small>
                      Portföy: <a href={app.portfolioUrl} target="_blank" rel="noreferrer">{app.portfolioUrl}</a>
                    </small>
                  )}
                  {app.status === 'pending' ? (
                    <div className="admin-user-actions">
                      <input
                        style={{ flex: 1, minWidth: 220 }}
                        maxLength={300}
                        placeholder="Karar notu (isteğe bağlı, kullanıcıya bildirim olarak gider)"
                        value={reviewNotes[app.id] ?? ''}
                        onChange={(e) => setReviewNotes((prev) => ({ ...prev, [app.id]: e.target.value }))}
                      />
                      <div className="inline-form">
                        <button
                          className="primary"
                          disabled={busy}
                          onClick={() => void handleReviewApplication(app, 'approve')}>
                          <CheckCircle2 size={14} /> Onayla
                        </button>
                        <button
                          className="danger-btn"
                          disabled={busy}
                          onClick={() => void handleReviewApplication(app, 'reject')}>
                          <XCircle size={14} /> Reddet
                        </button>
                      </div>
                    </div>
                  ) : (
                    <small className="muted">
                      Değerlendiren: @{app.reviewedByUsername ?? '—'}
                      {app.reviewedAt ? ` · ${formatDate(app.reviewedAt)}` : ''}
                      {app.reviewNote ? ` · Not: ${app.reviewNote}` : ''}
                    </small>
                  )}
                </div>
              ))}
            </div>
          )}
        </div>
      )}

      {tab === 'mangas' && (
        <div className="leaderboard-grid">
          <form className="community-panel stack" onSubmit={handleSaveManga}>
            <div className="friend-row">
              <h3>{editingMangaId ? `Mangayı Düzenle (#${editingMangaId})` : 'Yeni Manga Ekle'}</h3>
              {editingMangaId && <button type="button" className="secondary" onClick={resetMangaForm}>İptal</button>}
            </div>
            <div className="form-grid">
              <label>Başlık<input value={mangaForm.title} onChange={(e) => setMangaForm({ ...mangaForm, title: e.target.value })} required /></label>
              <label>Japonca Başlık<input value={mangaForm.japaneseTitle} onChange={(e) => setMangaForm({ ...mangaForm, japaneseTitle: e.target.value })} /></label>
            </div>
            <div className="form-grid">
              <label>Yazar<input value={mangaForm.author} onChange={(e) => setMangaForm({ ...mangaForm, author: e.target.value })} required /></label>
              <label>Türler (virgülle)<input value={mangaForm.genresText} onChange={(e) => setMangaForm({ ...mangaForm, genresText: e.target.value })} required /></label>
            </div>
            <label>Özet<textarea rows={3} value={mangaForm.summary} onChange={(e) => setMangaForm({ ...mangaForm, summary: e.target.value })} required /></label>
            <div className="inline-form">
              <label style={{ flex: 1 }}>
                Kapak Yolu / URL
                <input value={mangaForm.cover} onChange={(e) => setMangaForm({ ...mangaForm, cover: e.target.value })} required />
              </label>
              <label className="secondary upload-btn" style={{ marginTop: 22 }}>
                <Upload size={14} /> {uploading ? 'Yükleniyor…' : 'Kapak yükle'}
                <input type="file" accept="image/*" hidden disabled={uploading} onChange={(e) => void handleCoverUpload(e)} />
              </label>
            </div>
            <div className="form-grid">
              <label>
                Durum
                <select value={mangaForm.status} onChange={(e) => setMangaForm({ ...mangaForm, status: e.target.value })}>
                  <option value="Devam Ediyor">Devam Ediyor</option>
                  <option value="Tamamlandı">Tamamlandı</option>
                </select>
              </label>
              <label>Başlangıç Puanı<input type="number" step="0.1" min="1" max="10" value={mangaForm.rating} onChange={(e) => setMangaForm({ ...mangaForm, rating: e.target.value })} /></label>
              <label>Toplam Bölüm<input type="number" min="0" value={mangaForm.chapters} onChange={(e) => setMangaForm({ ...mangaForm, chapters: e.target.value })} /></label>
              <label>Yıl<input type="number" min="1900" max="2100" value={mangaForm.year} onChange={(e) => setMangaForm({ ...mangaForm, year: e.target.value })} /></label>
            </div>
            <button className="primary align-start" disabled={busy}>{editingMangaId ? 'Güncelle' : 'Manga ekle'}</button>
          </form>

          <div className="community-panel stack">
            <h3>Mevcut Katalog ({mangas.length})</h3>
            {mangas.map((m) => (
              <div key={m.id} className="friend-row rule-item">
                <div>
                  <strong>{m.title}</strong>
                  <div><small className="muted">{m.author} · {m.status} · {m.uploadedChapters ?? 0} yüklü bölüm</small></div>
                </div>
                <div className="inline-form">
                  <button className="secondary" onClick={() => startEditManga(m)}>Düzenle</button>
                  {isStaffUser && (
                    <button
                      className="danger-btn"
                      disabled={busy}
                      onClick={() => {
                        if (window.confirm(`"${m.title}" mangasını silmek istediğine emin misin?`)) {
                          void run(async () => {
                            await api(`/admin/mangas/${m.id}`, 'DELETE')
                            if (editingMangaId === m.id) resetMangaForm()
                            await onCatalogChanged()
                          }, `"${m.title}" silindi.`)
                        }
                      }}>
                      <Trash2 size={14} /> Sil
                    </button>
                  )}
                </div>
              </div>
            ))}
          </div>
        </div>
      )}

      {tab === 'chapters' && (
        <div className="leaderboard-grid">
          <form className="community-panel stack" onSubmit={handleCreateChapter}>
            <h3>Mangaya Bölüm Ekle</h3>
            <label>
              Manga Seç
              <select value={chapterMangaId} onChange={(e) => setChapterMangaId(Number(e.target.value))}>
                {mangas.map((m) => <option key={m.id} value={m.id}>{m.title}</option>)}
              </select>
            </label>
            <div className="form-grid">
              <label>Bölüm No<input type="number" step="0.5" min="0.5" value={chapterNum} onChange={(e) => setChapterNum(e.target.value)} required /></label>
              <label>Bölüm Başlığı<input value={chapterTitle} onChange={(e) => setChapterTitle(e.target.value)} placeholder="Örn: Başlangıç" /></label>
            </div>
            <div className="friend-row">
              <span className="muted">Sayfa Görselleri (her satıra 1 URL veya dosya yükle)</span>
              <label className="secondary upload-btn">
                <Upload size={14} /> {uploading ? 'Yükleniyor…' : 'Sayfa görseli yükle'}
                <input type="file" accept="image/*" multiple hidden disabled={uploading} onChange={(e) => void handlePageFilesUpload(e)} />
              </label>
            </div>
            <textarea
              rows={5}
              value={pageUrlsText}
              onChange={(e) => setPageUrlsText(e.target.value)}
              placeholder={'/uploads/sayfa1.jpg\n/uploads/sayfa2.jpg'}
              required
            />
            <button className="primary align-start" disabled={busy || !chapterMangaId}>Bölümü yayınla</button>
          </form>

          <div className="community-panel stack">
            <h3>Yüklü Bölümler ({chapters.length})</h3>
            {chapters.length === 0 ? (
              <p className="muted">Bu manga için henüz bölüm yüklenmemiş.</p>
            ) : (
              chapters.map((ch) => (
                <div key={ch.id} className="friend-row rule-item">
                  <div>
                    <strong>Bölüm {ch.chapterNumber} · {ch.title}</strong>
                    <div><small className="muted">{ch.pageCount} sayfa · {formatDate(ch.createdAt)}</small></div>
                  </div>
                  {isStaffUser && (
                    <button
                      className="danger-btn"
                      disabled={busy}
                      onClick={() => void run(async () => {
                        await api(`/admin/chapters/${ch.id}`, 'DELETE')
                        await loadChapters(chapterMangaId)
                        await onCatalogChanged()
                      }, `Bölüm ${ch.chapterNumber} silindi.`)}>
                      <Trash2 size={14} /> Sil
                    </button>
                  )}
                </div>
              ))
            )}
          </div>
        </div>
      )}

      {tab === 'announcements' && (
        <div className="community-layout">
          <form
            className="community-panel stack"
            onSubmit={(e) => {
              e.preventDefault()
              void run(async () => {
                await api<SiteAnnouncement>('/announcements', 'POST', {
                  title: annTitle,
                  body: annBody,
                  variant: annVariant,
                  isActive: true,
                })
                setAnnTitle('')
                setAnnBody('')
                setAnnVariant('info')
                await loadAnnouncements()
              }, 'Site duyurusu yayınlandı.')
            }}>
            <h3>Yeni Site Duyuru Bandı</h3>
            <label>
              Başlık
              <input value={annTitle} onChange={(e) => setAnnTitle(e.target.value)} minLength={3} maxLength={120} required />
            </label>
            <label>
              Mesaj
              <textarea rows={3} value={annBody} onChange={(e) => setAnnBody(e.target.value)} minLength={5} maxLength={400} required />
            </label>
            <label>
              Görünüm Türü
              <select value={annVariant} onChange={(e) => setAnnVariant(e.target.value as 'info' | 'warning' | 'promo')}>
                <option value="info">Bilgi (Yeşil)</option>
                <option value="promo">Güncelleme / Etkinlik (Vurgulu)</option>
                <option value="warning">Uyarı / Bakım (Turuncu)</option>
              </select>
            </label>
            <button className="primary align-start" disabled={busy}>Duyuruyu Yayınla</button>
          </form>

          <div className="community-panel stack">
            <div className="friend-row">
              <h3>Kayıtlı Duyurular ({announcements.length})</h3>
              <button className="secondary" disabled={busy} onClick={() => void run(loadAnnouncements)}>Yenile</button>
            </div>
            {announcements.length === 0 ? (
              <p className="muted">Henüz duyuru eklenmemiş.</p>
            ) : (
              announcements.map((a) => (
                <div key={a.id} className="friend-row rule-item">
                  <div>
                    <div className="inline-form">
                      <strong>{a.title}</strong>
                      <span className={a.isActive ? 'points-pill' : 'role-badge role-moderator'}>
                        {a.isActive ? 'Yayında' : 'Pasif'}
                      </span>
                    </div>
                    <small className="muted">{a.body} · {formatDate(a.createdAt)}</small>
                  </div>
                  <div className="inline-form">
                    <button
                      className="secondary compact-btn"
                      disabled={busy}
                      onClick={() => void run(async () => {
                        await api(`/announcements/${a.id}/toggle`, 'PUT')
                        await loadAnnouncements()
                      }, 'Duyuru durumu güncellendi.')}>
                      {a.isActive ? 'Pasifleştir' : 'Aktifleştir'}
                    </button>
                    <button
                      className="danger-btn compact-btn"
                      disabled={busy}
                      onClick={() => void run(async () => {
                        await api(`/announcements/${a.id}`, 'DELETE')
                        await loadAnnouncements()
                      }, 'Duyuru silindi.')}>
                      <Trash2 size={13} />
                    </button>
                  </div>
                </div>
              ))
            )}
          </div>
        </div>
      )}

      {tab === 'audit' && (
        <div className="community-panel stack">
          <div className="friend-row">
            <h3>Denetim Kaydı (Son İşlemler)</h3>
            <button className="secondary" disabled={busy} onClick={() => void run(loadAudit)}>Yenile</button>
          </div>
          {auditLogs.length === 0 ? (
            <p className="muted">Henüz kaydedilmiş yönetim işlemi yok.</p>
          ) : (
            <div className="rules-list">
              {auditLogs.map((log) => (
                <div key={log.id} className="friend-row rule-item">
                  <div>
                    <strong>@{log.actorUsername}</strong>{' '}
                    <span className="points-pill">{log.action}</span>{' '}
                    <span>{log.target}</span>
                    {log.details && <small className="muted"> · {log.details}</small>}
                  </div>
                  <small className="muted">{formatDate(log.createdAt)}</small>
                </div>
              ))}
            </div>
          )}
        </div>
      )}
    </section>
  )
}
