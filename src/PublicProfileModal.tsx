import { useEffect, useState } from 'react'
import { UserPlus } from 'lucide-react'
import { Modal } from './Account'
import { api, errorText, formatDate, mediaUrl, roleLabel, type PublicProfile, type User } from './api'

export function PublicProfileModal({
  username,
  currentUser,
  onClose,
}: {
  username: string
  currentUser: User | null
  onClose: () => void
}) {
  const [profile, setProfile] = useState<PublicProfile | null>(null)
  const [loading, setLoading] = useState(true)
  const [sending, setSending] = useState(false)
  const [statusMsg, setStatusMsg] = useState('')
  const [error, setError] = useState('')

  useEffect(() => {
    let active = true
    setLoading(true)
    setError('')
    setStatusMsg('')
    api<PublicProfile>(`/profile/${encodeURIComponent(username)}`)
      .then((res) => { if (active) setProfile(res) })
      .catch((err) => { if (active) setError(errorText(err)) })
      .finally(() => { if (active) setLoading(false) })
    return () => { active = false }
  }, [username])

  async function addFriend() {
    if (!profile || sending) return
    setSending(true)
    setError('')
    try {
      await api(`/social/friends/${profile.id}`, 'POST')
      setStatusMsg('Arkadaşlık isteği gönderildi!')
    } catch (err) {
      setError(errorText(err))
    } finally {
      setSending(false)
    }
  }

  const badge = profile ? roleLabel(profile.role) : ''
  const unlockedBadges = profile?.badges.filter((b) => b.unlocked) ?? []

  return (
    <Modal label={`@${username} profili`} close={onClose} className="public-profile-dialog">
      {loading && <p className="muted">Profil yükleniyor…</p>}
      {error && <p role="alert" className="error">{error}</p>}
      {profile && (
        <div className="stack">
          <div className="profile-hero">
            <div className="avatar-large">
              {profile.avatarUrl
                ? <img src={mediaUrl(profile.avatarUrl)} alt={profile.username} />
                : <span>{profile.username[0]?.toUpperCase()}</span>}
            </div>
            <div className="stack">
              <div className="inline-form">
                <h2>@{profile.username}</h2>
                {badge && <span className={`role-badge role-${profile.role}`}>{badge}</span>}
              </div>
              <div className="inline-form">
                <span className="points-pill">{profile.title} · Sv. {profile.level}</span>
                <span className="muted">
                  {profile.rank ? `#${profile.rank} sırada · ` : ''}{profile.totalPoints} puan
                </span>
              </div>
              <small className="muted">Katılım: {formatDate(profile.createdAt)}</small>
              {profile.bio && <p>{profile.bio}</p>}
              {currentUser && currentUser.id !== profile.id && (
                <div className="inline-form">
                  <button className="primary" disabled={sending || !!statusMsg} onClick={() => void addFriend()}>
                    <UserPlus size={15} /> {statusMsg || (sending ? 'Gönderiliyor…' : 'Arkadaş ekle')}
                  </button>
                </div>
              )}
            </div>
          </div>

          <div className="stats-grid compact-stats">
            <div className="stat-box"><strong>{profile.stats.favoritesCount}</strong><span>Favori</span></div>
            <div className="stat-box"><strong>{profile.stats.readingCount}</strong><span>Okuyor</span></div>
            <div className="stat-box"><strong>{profile.stats.completedCount}</strong><span>Bitti</span></div>
            <div className="stat-box"><strong>{profile.stats.ratingsCount}</strong><span>Puan</span></div>
            <div className="stat-box"><strong>{profile.stats.commentsCount}</strong><span>Yorum</span></div>
            <div className="stat-box"><strong>{profile.stats.friendsCount}</strong><span>Arkadaş</span></div>
          </div>

          <div className="stack">
            <h3>Rozetler ({unlockedBadges.length}/{profile.badges.length})</h3>
            {unlockedBadges.length === 0 ? (
              <p className="muted">Henüz açılmış rozet yok.</p>
            ) : (
              <div className="badge-grid">
                {unlockedBadges.map((b) => (
                  <div key={b.code} className="badge-card unlocked" title={b.description}>
                    <span className="badge-ico">{b.icon}</span>
                    <div>
                      <strong>{b.name}</strong>
                      <small className="muted">{b.description}</small>
                    </div>
                  </div>
                ))}
              </div>
            )}
          </div>
        </div>
      )}
    </Modal>
  )
}
