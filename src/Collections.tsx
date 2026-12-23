import { useEffect, useState, type FormEvent } from 'react'
import { BookMarked, Edit2, Globe, Lock, Plus, Star, Trash2, X } from 'lucide-react'
import { Modal } from './Account'
import {
  api,
  errorText,
  formatDate,
  isStaff,
  mediaUrl,
  roleLabel,
  type User,
  type UserCollection,
} from './api'
import type { Manga } from './data'

export function Collections({
  user,
  mangas,
  signIn,
  onOpenUser,
  onOpenManga,
}: {
  user: User | null
  mangas: Manga[]
  signIn: () => void
  onOpenUser: (username: string) => void
  onOpenManga: (mangaId: number) => void
}) {
  const [scope, setScope] = useState<'community' | 'mine'>('community')
  const [collections, setCollections] = useState<UserCollection[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [showCreate, setShowCreate] = useState(false)

  // New / Edit collection modal state
  const [editingId, setEditingId] = useState<number | null>(null)
  const [title, setTitle] = useState('')
  const [description, setDescription] = useState('')
  const [isPublic, setIsPublic] = useState(true)
  const [saving, setSaving] = useState(false)
  const [formErr, setFormErr] = useState('')

  // Add item drafts per collection
  const [itemDrafts, setItemDrafts] = useState<Record<number, { mangaId: string; note: string }>>({})
  const [busyId, setBusyId] = useState<number | null>(null)

  async function loadCollections(targetScope = scope) {
    if (targetScope === 'mine' && !user) {
      setCollections([])
      setLoading(false)
      return
    }
    setLoading(true)
    setError('')
    try {
      const data = await api<UserCollection[]>(`/collections?mine=${targetScope === 'mine'}`)
      setCollections(data)
    } catch (err) {
      setError(errorText(err))
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => {
    void loadCollections(scope)
  }, [scope, user?.id])

  function openCreateModal() {
    setEditingId(null)
    setTitle('')
    setDescription('')
    setIsPublic(true)
    setFormErr('')
    setShowCreate(true)
  }

  function openEditModal(col: UserCollection) {
    setEditingId(col.id)
    setTitle(col.title)
    setDescription(col.description)
    setIsPublic(col.isPublic)
    setFormErr('')
    setShowCreate(true)
  }

  async function handleSaveCollection(event: FormEvent) {
    event.preventDefault()
    if (saving) return
    setSaving(true)
    setFormErr('')
    try {
      if (editingId) {
        const updated = await api<UserCollection>(`/collections/${editingId}`, 'PUT', { title, description, isPublic })
        setCollections((prev) => prev.map((c) => (c.id === updated.id ? updated : c)))
      } else {
        const created = await api<UserCollection>('/collections', 'POST', { title, description, isPublic })
        setCollections((prev) => [created, ...prev])
      }
      setShowCreate(false)
    } catch (err) {
      setFormErr(errorText(err))
    } finally {
      setSaving(false)
    }
  }

  async function handleDeleteCollection(id: number) {
    if (busyId) return
    if (!window.confirm('Bu koleksiyonu silmek istediğine emin misin?')) return
    setBusyId(id)
    setError('')
    try {
      await api(`/collections/${id}`, 'DELETE')
      setCollections((prev) => prev.filter((c) => c.id !== id))
    } catch (err) {
      setError(errorText(err))
    } finally {
      setBusyId(null)
    }
  }

  async function handleAddItem(collectionId: number, event: FormEvent) {
    event.preventDefault()
    const draft = itemDrafts[collectionId]
    const mangaId = Number(draft?.mangaId || mangas[0]?.id || 0)
    if (!mangaId || busyId) return
    setBusyId(collectionId)
    setError('')
    try {
      const updated = await api<UserCollection>(`/collections/${collectionId}/items`, 'POST', {
        mangaId,
        note: draft?.note ?? '',
      })
      setCollections((prev) => prev.map((c) => (c.id === updated.id ? updated : c)))
      setItemDrafts((prev) => ({ ...prev, [collectionId]: { mangaId: '', note: '' } }))
    } catch (err) {
      setError(errorText(err))
    } finally {
      setBusyId(null)
    }
  }

  async function handleRemoveItem(collectionId: number, mangaId: number) {
    if (busyId) return
    setBusyId(collectionId)
    setError('')
    try {
      const updated = await api<UserCollection>(`/collections/${collectionId}/items/${mangaId}`, 'DELETE')
      setCollections((prev) => prev.map((c) => (c.id === updated.id ? updated : c)))
    } catch (err) {
      setError(errorText(err))
    } finally {
      setBusyId(null)
    }
  }

  return (
    <section className="stack">
      <div className="heading">
        <div>
          <p className="label">KÜRATÖRLÜK & LİSTELER</p>
          <h2 className="inline-title"><BookMarked size={26} /> Manga Koleksiyonları</h2>
        </div>
        <div className="inline-form">
          <div className="filters">
            <button className={scope === 'community' ? 'selected' : ''} onClick={() => setScope('community')}>
              <Globe size={14} /> Topluluk
            </button>
            <button className={scope === 'mine' ? 'selected' : ''} onClick={() => setScope('mine')}>
              <Lock size={14} /> Koleksiyonlarım
            </button>
          </div>
          {user ? (
            <button className="primary" onClick={openCreateModal}>
              <Plus size={15} /> Yeni Koleksiyon
            </button>
          ) : (
            <button className="primary" onClick={signIn}>Koleksiyon oluşturmak için giriş yap</button>
          )}
        </div>
      </div>

      {error && <p role="alert" className="error">{error}</p>}

      {scope === 'mine' && !user ? (
        <div className="empty">
          <h3>Kendi koleksiyonlarını yönetmek için giriş yap</h3>
          <p>Sevdiğin temalara göre herkese açık veya gizli okuma listeleri oluşturabilirsin.</p>
          <button onClick={signIn}>Giriş yap</button>
        </div>
      ) : loading ? (
        <p className="muted">Koleksiyonlar yükleniyor…</p>
      ) : collections.length === 0 ? (
        <div className="empty">
          <h3>Henüz koleksiyon yok</h3>
          <p>İlk tematik manga listeni oluştur ve toplulukla paylaş!</p>
          {user ? <button onClick={openCreateModal}>İlk Koleksiyonu Oluştur</button> : <button onClick={signIn}>Giriş yap</button>}
        </div>
      ) : (
        <div className="collections-grid">
          {collections.map((col) => {
            const canEdit = !!(user && (user.id === col.owner.id || isStaff(user)))
            const isOwner = !!(user && user.id === col.owner.id)
            const badge = roleLabel(col.owner.role)
            const draft = itemDrafts[col.id] ?? { mangaId: String(mangas[0]?.id ?? ''), note: '' }

            return (
              <article key={col.id} className="community-panel collection-card stack">
                <div className="friend-row">
                  <div className="inline-form">
                    <h3 style={{ margin: 0 }}>{col.title}</h3>
                    <span className={col.isPublic ? 'points-pill' : 'role-badge role-moderator'}>
                      {col.isPublic ? 'Herkese Açık' : 'Gizli'}
                    </span>
                  </div>
                  {canEdit && (
                    <div className="inline-form">
                      <button className="secondary compact-btn" onClick={() => openEditModal(col)} title="Düzenle">
                        <Edit2 size={13} />
                      </button>
                      <button
                        className="danger-btn compact-btn"
                        disabled={busyId === col.id}
                        onClick={() => void handleDeleteCollection(col.id)}
                        title="Sil">
                        <Trash2 size={13} />
                      </button>
                    </div>
                  )}
                </div>

                {col.description && <p className="muted">{col.description}</p>}

                <div className="inline-form">
                  <button type="button" className="user-link" onClick={() => onOpenUser(col.owner.username)}>
                    <strong>@{col.owner.username}</strong>
                  </button>
                  {badge && <span className={`role-badge role-${col.owner.role}`}>{badge}</span>}
                  <small className="muted">
                    · Sv.{col.owner.level} · {col.items.length} seri · {formatDate(col.updatedAt)}
                  </small>
                </div>

                {col.items.length === 0 ? (
                  <p className="muted" style={{ fontSize: 13 }}>Bu koleksiyona henüz manga eklenmemiş.</p>
                ) : (
                  <div className="collection-items-list">
                    {col.items.map((item) => (
                      <div key={item.mangaId} className="collection-item-chip">
                        <img
                          src={mediaUrl(item.mangaCover)}
                          alt={item.mangaTitle}
                          onClick={() => onOpenManga(item.mangaId)}
                        />
                        <div className="collection-item-meta" onClick={() => onOpenManga(item.mangaId)}>
                          <strong>{item.mangaTitle}</strong>
                          <small className="muted">
                            <Star size={11} fill="currentColor" style={{ color: '#f8cd73', verticalAlign: '-1px' }} />{' '}
                            {item.rating.toLocaleString('tr-TR')} · {item.chapters} bölüm
                          </small>
                          {item.note && <small className="collection-note">“{item.note}”</small>}
                        </div>
                        {canEdit && (
                          <button
                            type="button"
                            className="text-btn"
                            disabled={busyId === col.id}
                            onClick={() => void handleRemoveItem(col.id, item.mangaId)}
                            title="Koleksiyondan çıkar">
                            <X size={14} />
                          </button>
                        )}
                      </div>
                    ))}
                  </div>
                )}

                {isOwner && mangas.length > 0 && (
                  <form className="inline-form collection-add-form" onSubmit={(e) => void handleAddItem(col.id, e)}>
                    <select
                      aria-label="Eklenecek manga"
                      value={draft.mangaId}
                      onChange={(e) =>
                        setItemDrafts((p) => ({ ...p, [col.id]: { ...draft, mangaId: e.target.value } }))
                      }>
                      {mangas.map((m) => (
                        <option key={m.id} value={m.id}>{m.title}</option>
                      ))}
                    </select>
                    <input
                      value={draft.note}
                      maxLength={160}
                      placeholder="Kısa not (isteğe bağlı)…"
                      onChange={(e) =>
                        setItemDrafts((p) => ({ ...p, [col.id]: { ...draft, note: e.target.value } }))
                      }
                    />
                    <button className="secondary" disabled={busyId === col.id}>
                      <Plus size={14} /> Ekle
                    </button>
                  </form>
                )}
              </article>
            )
          })}
        </div>
      )}

      {showCreate && (
        <Modal label={editingId ? 'Koleksiyonu Düzenle' : 'Yeni Koleksiyon'} close={() => { if (!saving) setShowCreate(false) }}>
          <form className="stack" onSubmit={handleSaveCollection}>
            <h2>{editingId ? 'Koleksiyonu Düzenle' : 'Yeni Koleksiyon Oluştur'}</h2>
            <label>
              Koleksiyon Adı
              <input
                value={title}
                onChange={(e) => setTitle(e.target.value)}
                minLength={2}
                maxLength={80}
                placeholder="Örn: Hafta Sonu Maratonu, En İyi Seinen…"
                required
              />
            </label>
            <label>
              Açıklama (isteğe bağlı)
              <textarea
                rows={3}
                maxLength={320}
                value={description}
                onChange={(e) => setDescription(e.target.value)}
                placeholder="Bu koleksiyondaki serilerin ortak temasını anlat…"
              />
            </label>
            <label className="checkbox-inline">
              <input type="checkbox" checked={isPublic} onChange={(e) => setIsPublic(e.target.checked)} />
              <span>Herkese açık (topluluk sekmesinde görünsün)</span>
            </label>
            {formErr && <p role="alert" className="error">{formErr}</p>}
            <button className="primary align-start" disabled={saving}>
              {saving ? 'Kaydediliyor…' : editingId ? 'Değişiklikleri Kaydet' : 'Koleksiyonu Oluştur'}
            </button>
          </form>
        </Modal>
      )}
    </section>
  )
}
