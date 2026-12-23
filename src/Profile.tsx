import { useEffect, useState, type ChangeEvent, type FormEvent } from 'react'
import { Award, KeyRound, LogOut, PenTool, Shield, Trophy, Upload, User as UserIcon } from 'lucide-react'
import {
  api,
  canManageCatalog,
  errorText,
  formatDate,
  mediaUrl,
  roleLabel,
  uploadImage,
  type ApplicationRole,
  type MyProfile,
  type RoleApplication,
  type User,
} from './api'

const statusLabels: Record<RoleApplication['status'], string> = {
  pending: '⏳ İnceleniyor',
  approved: '✅ Onaylandı',
  rejected: '❌ Reddedildi',
}

export function Profile({
  user,
  onUserUpdated,
  onLoggedOut,
  onNavigate,
  scrollToApplications,
  preferredApplicationRole,
  onScrolledToApplications,
}: {
  user: User
  onUserUpdated: (updated: User) => void
  onLoggedOut: () => void
  onNavigate: (page: 'reading' | 'leaderboard' | 'admin' | 'favorites') => void
  scrollToApplications?: boolean
  preferredApplicationRole?: ApplicationRole
  onScrolledToApplications?: () => void
}) {
  const [profile, setProfile] = useState<MyProfile | null>(null)
  const [applications, setApplications] = useState<RoleApplication[]>([])
  const [appRole, setAppRole] = useState<ApplicationRole>(preferredApplicationRole ?? (user.role === 'author' ? 'moderator' : 'author'))
  const [appMessage, setAppMessage] = useState('')
  const [appPortfolio, setAppPortfolio] = useState('')
  const [appBusy, setAppBusy] = useState(false)
  const [appMsg, setAppMsg] = useState('')
  const [appErr, setAppErr] = useState('')
  const [firstName, setFirstName] = useState(user.firstName)
  const [lastName, setLastName] = useState(user.lastName)
  const [bio, setBio] = useState(user.bio ?? '')
  const [avatarUrl, setAvatarUrl] = useState(user.avatarUrl ?? '')

  const [currentPassword, setCurrentPassword] = useState('')
  const [newPassword, setNewPassword] = useState('')
  const [securityMsg, setSecurityMsg] = useState('')
  const [securityErr, setSecurityErr] = useState('')
  const [securityBusy, setSecurityBusy] = useState(false)

  const [busy, setBusy] = useState(false)
  const [uploading, setUploading] = useState(false)
  const [savedMsg, setSavedMsg] = useState('')
  const [error, setError] = useState('')

  async function loadProfile() {
    setError('')
    try {
      const data = await api<MyProfile>('/profile/me')
      setProfile(data)
      setFirstName(data.firstName)
      setLastName(data.lastName)
      setBio(data.bio ?? '')
      setAvatarUrl(data.avatarUrl ?? '')
    } catch (err) {
      setError(errorText(err))
    }
  }

  async function loadApplications() {
    try {
      setApplications(await api<RoleApplication[]>('/applications/mine'))
    } catch { /* ignore */ }
  }

  useEffect(() => {
    void loadProfile()
    void loadApplications()
  }, [user.id])

  useEffect(() => {
    if (preferredApplicationRole) setAppRole(preferredApplicationRole)
  }, [preferredApplicationRole])

  useEffect(() => {
    if (!scrollToApplications) return
    const timer = window.setTimeout(() => {
      document.getElementById('role-applications')?.scrollIntoView({ behavior: 'smooth', block: 'start' })
      onScrolledToApplications?.()
    }, 150)
    return () => window.clearTimeout(timer)
  }, [scrollToApplications, profile, onScrolledToApplications])

  async function submitApplication(event: FormEvent) {
    event.preventDefault()
    setAppBusy(true)
    setAppErr('')
    setAppMsg('')
    try {
      await api<RoleApplication>('/applications', 'POST', {
        requestedRole: appRole,
        message: appMessage,
        portfolioUrl: appPortfolio.trim() || null,
      })
      setAppMessage('')
      setAppPortfolio('')
      setAppMsg(appRole === 'author'
        ? 'Yazarlık başvurun alındı! Yönetici incelemesinden sonra bildirim alacaksın.'
        : 'Moderatörlük başvurun alındı! Yönetici incelemesinden sonra bildirim alacaksın.')
      await loadApplications()
    } catch (err) {
      setAppErr(errorText(err))
    } finally {
      setAppBusy(false)
    }
  }

  async function saveProfile(event: FormEvent) {
    event.preventDefault()
    setBusy(true)
    setError('')
    setSavedMsg('')
    try {
      const res = await api<{ user: User }>('/profile/me', 'PUT', {
        firstName,
        lastName,
        bio: bio.trim() || null,
        avatarUrl: avatarUrl.trim() || null,
      })
      onUserUpdated(res.user)
      setSavedMsg('Profil bilgilerin güncellendi.')
      await loadProfile()
    } catch (err) {
      setError(errorText(err))
    } finally {
      setBusy(false)
    }
  }

  async function onAvatarFile(event: ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0]
    if (!file) return
    setUploading(true)
    setError('')
    setSavedMsg('')
    try {
      const url = await uploadImage('/profile/avatar', file)
      setAvatarUrl(url)
      onUserUpdated({ ...user, avatarUrl: url })
      setSavedMsg('Profil resmi yüklendi!')
      await loadProfile()
    } catch (err) {
      setError(errorText(err))
    } finally {
      setUploading(false)
      event.target.value = ''
    }
  }

  async function changePassword(event: FormEvent) {
    event.preventDefault()
    setSecurityBusy(true)
    setSecurityErr('')
    setSecurityMsg('')
    try {
      await api('/auth/change-password', 'POST', { currentPassword, newPassword })
      setCurrentPassword('')
      setNewPassword('')
      setSecurityMsg('Şifren güncellendi ve diğer cihazlardaki oturumlar kapatıldı.')
    } catch (err) {
      setSecurityErr(errorText(err))
    } finally {
      setSecurityBusy(false)
    }
  }

  async function logoutAllDevices() {
    if (!window.confirm('Bu cihaz dahil tüm cihazlardaki oturumlarını kapatmak istiyor musun?')) return
    setSecurityBusy(true)
    setSecurityErr('')
    try {
      await api('/auth/logout-all', 'POST')
      onLoggedOut()
    } catch (err) {
      setSecurityErr(errorText(err))
      setSecurityBusy(false)
    }
  }

  const badge = roleLabel(user.role)
  const rank = profile?.rank
  const unlockedCount = profile?.badges.filter((b) => b.unlocked).length ?? 0

  return (
    <section className="stack">
      <div className="heading">
        <div>
          <p className="label">HESABIM</p>
          <h2 className="inline-title"><UserIcon size={26} /> @{user.username}</h2>
        </div>
        <div className="inline-form">
          <button className="secondary" onClick={() => onNavigate('reading')}>Okuma Listem</button>
          <button className="secondary" onClick={() => onNavigate('favorites')}>Favorilerim</button>
          <button className="secondary" onClick={() => onNavigate('leaderboard')}><Trophy size={15} /> Liderlik</button>
          {canManageCatalog(user) && (
            <button className="primary" onClick={() => onNavigate('admin')}>
              <Shield size={15} /> {user.role === 'admin' ? 'Admin Paneli' : user.role === 'moderator' ? 'Mod Paneli' : 'Yazar Paneli'}
            </button>
          )}
        </div>
      </div>

      {error && <p role="alert" className="error">{error}</p>}
      {!profile && !error && <p role="status" className="muted">Hesap bilgileri yükleniyor…</p>}

      {profile && (
        <>
          <div className="community-panel profile-hero hero-glow-card">
            <div className="profile-avatar-col">
              <div className="avatar-large">
                {profile.avatarUrl
                  ? <img src={mediaUrl(profile.avatarUrl)} alt={profile.username} />
                  : <span>{profile.username[0]?.toUpperCase()}</span>}
              </div>
              <label className="secondary upload-btn">
                <Upload size={14} /> {uploading ? 'Yükleniyor…' : 'Fotoğraf yükle'}
                <input type="file" accept="image/*" hidden disabled={uploading} onChange={(e) => void onAvatarFile(e)} />
              </label>
            </div>

            <div className="stack">
              <div className="inline-form">
                <h3>{profile.firstName} {profile.lastName}</h3>
                {badge && <span className={`role-badge role-${profile.role}`}>{badge}</span>}
                <span className="points-pill">{rank?.title} · Sv. {rank?.level}</span>
              </div>
              <p className="muted">@{profile.username} · {profile.email} · Katılım: {formatDate(profile.createdAt)}</p>
              {profile.bio && <p>{profile.bio}</p>}
              {rank && (
                <p className="muted">
                  Liderlik sırası: <strong>{rank.rank ? `#${rank.rank}` : '—'}</strong> · Toplam puan: <strong>{rank.totalPoints}</strong>
                  {rank.nextTitle ? ` · Sonraki rütbe (${rank.nextTitle}): ${rank.nextTitleRemaining} puan` : ''}
                </p>
              )}
            </div>
          </div>

          <div className="stats-grid">
            <div className="stat-box"><strong>{profile.stats.favoritesCount}</strong><span>Favori</span></div>
            <div className="stat-box"><strong>{profile.stats.readingCount}</strong><span>Okuyor</span></div>
            <div className="stat-box"><strong>{profile.stats.completedCount}</strong><span>Tamamlandı</span></div>
            <div className="stat-box"><strong>{profile.stats.ratingsCount}</strong><span>Puan</span></div>
            <div className="stat-box"><strong>{profile.stats.commentsCount}</strong><span>Yorum</span></div>
            <div className="stat-box"><strong>{profile.stats.friendsCount}</strong><span>Arkadaş</span></div>
          </div>

          <section className="community-panel stack">
            <div className="friend-row">
              <h3 className="inline-title"><Award size={19} /> Rozetlerim ({unlockedCount} / {profile.badges.length})</h3>
            </div>
            <div className="badge-grid">
              {profile.badges.map((b) => (
                <div key={b.code} className={`badge-card ${b.unlocked ? 'unlocked' : 'locked'}`}>
                  <span className="badge-ico">{b.icon}</span>
                  <div>
                    <strong>{b.name}</strong>
                    <div><small className="muted">{b.description}</small></div>
                  </div>
                </div>
              ))}
            </div>
          </section>

          <section id="role-applications" className="community-panel stack">
            <div className="friend-row">
              <h3 className="inline-title"><PenTool size={19} /> Ekip & Rol Başvuruları</h3>
              <button type="button" className="secondary compact-btn" onClick={() => void loadApplications()}>Yenile</button>
            </div>
            <p className="muted">
              <strong>Yazar</strong> olarak manga ve bölüm ekleyebilir, <strong>Moderatör</strong> olarak topluluk ve içerik düzenini koruyabilirsin.
            </p>

            {user.role === 'admin' ? (
              <p className="muted">Admin hesabı zaten tüm yetkilere sahip. Gelen başvuruları Admin Panelindeki <strong>Başvurular</strong> sekmesinden yönetebilirsin.</p>
            ) : (
              <div className="leaderboard-grid">
                <form className="stack" onSubmit={submitApplication}>
                  <label>
                    Başvurmak istediğin rol
                    <select value={appRole} onChange={(e) => setAppRole(e.target.value as ApplicationRole)}>
                      {user.role === 'user' && <option value="author">Yazar (Manga & bölüm ekleme)</option>}
                      {(user.role === 'user' || user.role === 'author') && <option value="moderator">Moderatör (Topluluk & içerik moderasyonu)</option>}
                    </select>
                  </label>
                  <label>
                    Başvuru notu / deneyimin
                    <textarea
                      rows={3}
                      minLength={10}
                      maxLength={600}
                      value={appMessage}
                      onChange={(e) => setAppMessage(e.target.value)}
                      placeholder="Neden bu rolü istiyorsun? Tecrüben veya paylaşmak istediğin çalışmalar…"
                      required
                    />
                  </label>
                  <label>
                    Portföy / örnek çalışma linki (isteğe bağlı)
                    <input
                      type="url"
                      maxLength={300}
                      value={appPortfolio}
                      onChange={(e) => setAppPortfolio(e.target.value)}
                      placeholder="https://..."
                    />
                  </label>
                  {appErr && <p role="alert" className="error">{appErr}</p>}
                  {appMsg && <p role="status" className="success-text">{appMsg}</p>}
                  <button
                    className="primary align-start"
                    disabled={appBusy || user.role === 'moderator'}>
                    {appBusy ? 'Gönderiliyor…' : user.role === 'moderator' ? 'Zaten Moderatörsün' : 'Başvuru Gönder'}
                  </button>
                </form>

                <div className="stack">
                  <h4>Başvurularım ({applications.length})</h4>
                  {applications.length === 0 ? (
                    <p className="muted">Henüz gönderdiğin bir başvuru yok.</p>
                  ) : (
                    <div className="rules-list">
                      {applications.map((item) => (
                        <div key={item.id} className="app-card">
                          <div className="friend-row">
                            <span className={`role-badge role-${item.requestedRole}`}>
                              {item.requestedRole === 'author' ? 'YAZAR' : 'MOD'}
                            </span>
                            <span className={`status-pill status-${item.status}`}>
                              {statusLabels[item.status]}
                            </span>
                          </div>
                          <p>{item.message}</p>
                          {item.portfolioUrl && (
                            <small>
                              <a href={item.portfolioUrl} target="_blank" rel="noreferrer">{item.portfolioUrl}</a>
                            </small>
                          )}
                          <small className="muted">
                            Gönderim: {formatDate(item.createdAt)}
                            {item.reviewedAt ? ` · Karar: ${formatDate(item.reviewedAt)}` : ''}
                          </small>
                          {item.reviewNote && (
                            <small className="app-review-note">Yönetici notu: {item.reviewNote}</small>
                          )}
                        </div>
                      ))}
                    </div>
                  )}
                </div>
              </div>
            )}
          </section>

          <div className="leaderboard-grid">
            <div className="stack">
              <form className="community-panel stack" onSubmit={saveProfile}>
                <h3>Profil Bilgilerini Düzenle</h3>
                <div className="form-grid">
                  <label>Ad<input value={firstName} onChange={(e) => setFirstName(e.target.value)} maxLength={60} required /></label>
                  <label>Soyad<input value={lastName} onChange={(e) => setLastName(e.target.value)} maxLength={60} required /></label>
                </div>
                <label>
                  Biyografi
                  <textarea value={bio} onChange={(e) => setBio(e.target.value)} maxLength={300} rows={3} placeholder="Kendinden ve sevdiğin mangalardan bahset..." />
                </label>
                <label>
                  Profil Resmi URL (isteğe bağlı)
                  <input value={avatarUrl} onChange={(e) => setAvatarUrl(e.target.value)} maxLength={500} placeholder="/uploads/avatars/... veya https://..." />
                </label>
                {savedMsg && <p className="success-text">{savedMsg}</p>}
                <button className="primary align-start" disabled={busy}>{busy ? 'Kaydediliyor…' : 'Değişiklikleri kaydet'}</button>
              </form>

              <form className="community-panel stack" onSubmit={changePassword}>
                <h3 className="inline-title"><KeyRound size={18} /> Güvenlik & Oturumlar</h3>
                <div className="form-grid">
                  <label>
                    Mevcut şifre
                    <input type="password" value={currentPassword} onChange={(e) => setCurrentPassword(e.target.value)} required />
                  </label>
                  <label>
                    Yeni şifre (en az 10 karakter)
                    <input type="password" minLength={10} maxLength={128} value={newPassword} onChange={(e) => setNewPassword(e.target.value)} required />
                  </label>
                </div>
                {securityErr && <p role="alert" className="error">{securityErr}</p>}
                {securityMsg && <p className="success-text">{securityMsg}</p>}
                <div className="inline-form">
                  <button className="primary" disabled={securityBusy}>Şifreyi değiştir</button>
                  <button type="button" className="danger-btn" disabled={securityBusy} onClick={() => void logoutAllDevices()}>
                    <LogOut size={14} /> Tüm cihazlardan çıkış yap
                  </button>
                </div>
              </form>
            </div>

            <section className="community-panel stack">
              <h3>Son Puan Hareketleri</h3>
              {profile.recentPoints.length === 0 ? (
                <p className="muted">Henüz puan kaydın yok.</p>
              ) : (
                <div className="rules-list">
                  {profile.recentPoints.map((item) => (
                    <div key={item.id} className="friend-row rule-item">
                      <div>
                        <strong>{item.label}</strong>
                        {item.note && <small className="muted"> · {item.note}</small>}
                        <div><small className="muted">{formatDate(item.createdAt)}</small></div>
                      </div>
                      <span className={`points-pill ${item.points < 0 ? 'negative' : ''}`}>
                        {item.points > 0 ? `+${item.points}` : item.points} puan
                      </span>
                    </div>
                  ))}
                </div>
              )}
            </section>
          </div>
        </>
      )}
    </section>
  )
}
