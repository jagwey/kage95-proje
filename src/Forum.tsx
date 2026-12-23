import { useEffect, useState, type FormEvent } from 'react'
import {
  ArrowLeft,
  ArrowUpDown,
  BookOpen,
  CheckCircle2,
  Edit2,
  Eye,
  Lock,
  MessageSquare,
  Pin,
  Plus,
  Search,
  ThumbsUp,
  Trash2,
} from 'lucide-react'
import { Modal } from './Account'
import { SpoilerText } from './Discussion'
import {
  api,
  errorText,
  formatDate,
  isStaff,
  mediaUrl,
  roleLabel,
  type ForumCategory,
  type ForumListResponse,
  type ForumReply,
  type ForumTopicDetail,
  type LikeToggleResult,
  type User,
} from './api'
import type { Manga } from './data'

type ForumSort = 'activity' | 'newest' | 'popular'

function ForumTopicView({
  topicId,
  categories,
  user,
  signIn,
  onBack,
  onOpenUser,
  onOpenManga,
  onDeleted,
}: {
  topicId: number
  categories: ForumCategory[]
  user: User | null
  signIn: () => void
  onBack: () => void
  onOpenUser: (username: string) => void
  onOpenManga: (mangaId: number) => void
  onDeleted: () => void
}) {
  const [topic, setTopic] = useState<ForumTopicDetail | null>(null)
  const [loading, setLoading] = useState(true)
  const [spoilerRevealed, setSpoilerRevealed] = useState(false)
  const [replySpoilerOpen, setReplySpoilerOpen] = useState<Record<number, boolean>>({})
  const [replyBody, setReplyBody] = useState('')
  const [replySpoiler, setReplySpoiler] = useState(false)
  const [editingTopic, setEditingTopic] = useState(false)
  const [editTitle, setEditTitle] = useState('')
  const [editBody, setEditBody] = useState('')
  const [editSpoiler, setEditSpoiler] = useState(false)
  const [editingReplyId, setEditingReplyId] = useState<number | null>(null)
  const [editReplyBody, setEditReplyBody] = useState('')
  const [editReplySpoiler, setEditReplySpoiler] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')

  async function loadDetail() {
    setError('')
    try {
      const data = await api<ForumTopicDetail>(`/forum/topics/${topicId}`)
      setTopic(data)
      setSpoilerRevealed(data.spoilerAutoUnlocked)
    } catch (err) {
      setError(errorText(err))
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => {
    setLoading(true)
    void loadDetail()
  }, [topicId, user?.id])

  async function handleLike() {
    if (!user) { signIn(); return }
    if (!topic) return
    try {
      const res = await api<LikeToggleResult>(`/forum/topics/${topic.id}/like`, 'POST')
      setTopic((cur) => cur ? { ...cur, likedByMe: res.liked, likeCount: res.likeCount } : cur)
    } catch (err) {
      setError(errorText(err))
    }
  }

  async function handleToggleFlag(flag: 'pin' | 'lock') {
    if (!topic || busy) return
    setBusy(true)
    setError('')
    try {
      const res = await api<{ isPinned: boolean; isLocked: boolean }>(`/forum/topics/${topic.id}/${flag}`, 'PUT')
      setTopic((cur) => cur ? { ...cur, isPinned: res.isPinned, isLocked: res.isLocked } : cur)
    } catch (err) {
      setError(errorText(err))
    } finally {
      setBusy(false)
    }
  }

  async function handleDeleteTopic() {
    if (!topic || busy) return
    if (!window.confirm('Bu forum konusunu kalıcı olarak silmek istediğine emin misin?')) return
    setBusy(true)
    try {
      await api(`/forum/topics/${topic.id}`, 'DELETE')
      onDeleted()
    } catch (err) {
      setError(errorText(err))
      setBusy(false)
    }
  }

  async function handleReplySubmit(event: FormEvent) {
    event.preventDefault()
    if (!topic || !replyBody.trim() || busy) return
    setBusy(true)
    setError('')
    try {
      const res = await api<{ reply: ForumReply }>(`/forum/topics/${topic.id}/replies`, 'POST', {
        body: replyBody,
        isSpoiler: replySpoiler,
      })
      setTopic((cur) => cur ? { ...cur, replyCount: cur.replyCount + 1, replies: [...cur.replies, res.reply] } : cur)
      setReplyBody('')
      setReplySpoiler(false)
    } catch (err) {
      setError(errorText(err))
    } finally {
      setBusy(false)
    }
  }

  async function handleDeleteReply(replyId: number) {
    if (!topic || busy) return
    setBusy(true)
    setError('')
    try {
      await api(`/forum/replies/${replyId}`, 'DELETE')
      setTopic((cur) => cur ? {
        ...cur,
        acceptedReplyId: cur.acceptedReplyId === replyId ? null : cur.acceptedReplyId,
        replyCount: Math.max(0, cur.replyCount - 1),
        replies: cur.replies.filter((r) => r.id !== replyId),
      } : cur)
    } catch (err) {
      setError(errorText(err))
    } finally {
      setBusy(false)
    }
  }

  async function handleSaveTopicEdit(event: FormEvent) {
    event.preventDefault()
    if (!topic || busy) return
    setBusy(true)
    setError('')
    try {
      const updated = await api<ForumTopicDetail>(`/forum/topics/${topic.id}`, 'PUT', {
        title: editTitle,
        body: editBody,
        isSpoiler: editSpoiler,
      })
      setTopic(updated)
      setEditingTopic(false)
    } catch (err) {
      setError(errorText(err))
    } finally {
      setBusy(false)
    }
  }

  async function handleSaveReplyEdit(replyId: number, event: FormEvent) {
    event.preventDefault()
    if (!topic || busy) return
    setBusy(true)
    setError('')
    try {
      const updated = await api<ForumReply>(`/forum/replies/${replyId}`, 'PUT', {
        body: editReplyBody,
        isSpoiler: editReplySpoiler,
      })
      setTopic((cur) => cur ? {
        ...cur,
        replies: cur.replies.map((r) => (r.id === updated.id ? updated : r)),
      } : cur)
      setEditingReplyId(null)
    } catch (err) {
      setError(errorText(err))
    } finally {
      setBusy(false)
    }
  }

  async function handleToggleReplyLike(replyId: number) {
    if (!user) { signIn(); return }
    if (!topic) return
    try {
      const res = await api<LikeToggleResult>(`/forum/replies/${replyId}/like`, 'POST')
      setTopic((cur) => cur ? {
        ...cur,
        replies: cur.replies.map((r) =>
          r.id === replyId ? { ...r, likedByMe: res.liked, likeCount: res.likeCount } : r
        ),
      } : cur)
    } catch (err) {
      setError(errorText(err))
    }
  }

  async function handleToggleAcceptReply(replyId: number) {
    if (!topic || busy) return
    setBusy(true)
    setError('')
    try {
      const res = await api<{ acceptedReplyId: number | null }>(`/forum/topics/${topic.id}/accept/${replyId}`, 'PUT')
      setTopic((cur) => cur ? { ...cur, acceptedReplyId: res.acceptedReplyId } : cur)
    } catch (err) {
      setError(errorText(err))
    } finally {
      setBusy(false)
    }
  }

  const catMeta = topic ? categories.find((c) => c.key === topic.category) : null
  const authorBadge = topic ? roleLabel(topic.author.role) : ''
  const canManageTopic = !!(user && topic && (user.id === topic.author.id || isStaff(user)))

  return (
    <section className="stack">
      <div className="friend-row">
        <button className="secondary" onClick={onBack}><ArrowLeft size={15} /> Foruma dön</button>
        {topic && (
          <div className="inline-form">
            {isStaff(user) && (
              <>
                <button className="secondary" disabled={busy} onClick={() => void handleToggleFlag('pin')}>
                  <Pin size={14} /> {topic.isPinned ? 'Sabitlemeyi kaldır' : 'Sabitle'}
                </button>
                <button className="secondary" disabled={busy} onClick={() => void handleToggleFlag('lock')}>
                  <Lock size={14} /> {topic.isLocked ? 'Kilidi aç' : 'Kilitle'}
                </button>
              </>
            )}
            {canManageTopic && (
              <>
                <button
                  className="secondary"
                  disabled={busy}
                  onClick={() => {
                    setEditTitle(topic.title)
                    setEditBody(topic.body)
                    setEditSpoiler(topic.isSpoiler)
                    setEditingTopic((v) => !v)
                  }}>
                  <Edit2 size={14} /> {editingTopic ? 'Vazgeç' : 'Düzenle'}
                </button>
                <button className="danger-btn" disabled={busy} onClick={() => void handleDeleteTopic()}>
                  <Trash2 size={14} /> Konuyu sil
                </button>
              </>
            )}
          </div>
        )}
      </div>

      {error && <p role="alert" className="error">{error}</p>}
      {loading && <p className="muted">Konu yükleniyor…</p>}

      {topic && (
        <>
          <article className="community-panel stack forum-detail-card">
            <div className="inline-form">
              {catMeta && (
                <span className="forum-cat-badge">
                  <span>{catMeta.kanji}</span> {catMeta.name}
                </span>
              )}
              {topic.isPinned && <span className="points-pill"><Pin size={11} /> Sabit</span>}
              {topic.isLocked && <span className="role-badge role-admin"><Lock size={11} /> Kilitli</span>}
              {topic.isSpoiler && <span className="role-badge role-moderator">SPOILER</span>}
              {topic.acceptedReplyId && (
                <span className="forum-accepted-badge"><CheckCircle2 size={12} /> Çözüldü</span>
              )}
              <span className="muted" style={{ fontSize: 12, display: 'inline-flex', alignItems: 'center', gap: 4 }}>
                <Eye size={13} /> {topic.viewCount} görüntülenme
              </span>
            </div>

            {editingTopic ? (
              <form className="stack" onSubmit={handleSaveTopicEdit}>
                <label>
                  Başlık
                  <input value={editTitle} onChange={(e) => setEditTitle(e.target.value)} minLength={3} maxLength={120} required />
                </label>
                <label>
                  İçerik
                  <textarea rows={5} value={editBody} onChange={(e) => setEditBody(e.target.value)} minLength={5} maxLength={3000} required />
                </label>
                <div className="friend-row">
                  <label className="checkbox-inline">
                    <input type="checkbox" checked={editSpoiler} onChange={(e) => setEditSpoiler(e.target.checked)} />
                    <span>Spoiler içeriyor</span>
                  </label>
                  <div className="inline-form">
                    <button type="button" className="secondary" onClick={() => setEditingTopic(false)}>İptal</button>
                    <button className="primary" disabled={busy}>Kaydet</button>
                  </div>
                </div>
              </form>
            ) : (
              <>
                <h2 style={{ margin: 0 }}>{topic.title}</h2>

                <div className="friend-row forum-author-bar">
                  <div className="inline-form">
                    <div className="avatar-mini">
                      {topic.author.avatarUrl
                        ? <img src={mediaUrl(topic.author.avatarUrl)} alt={topic.author.username} />
                        : <span>{topic.author.username[0]?.toUpperCase()}</span>}
                    </div>
                    <div>
                      <div>
                        <button type="button" className="user-link" onClick={() => onOpenUser(topic.author.username)}>
                          <strong>@{topic.author.username}</strong>
                        </button>
                        {authorBadge && <span className={`role-badge role-${topic.author.role}`}>{authorBadge}</span>}
                      </div>
                      <small className="muted">
                        {topic.author.title} · Sv. {topic.author.level} · {formatDate(topic.createdAt)}
                        {topic.updatedAt && <span className="forum-edited-tag"> · (düzenlendi)</span>}
                      </small>
                    </div>
                  </div>

                  <button className={`like-btn ${topic.likedByMe ? 'liked' : ''}`} onClick={() => void handleLike()}>
                    <ThumbsUp size={14} /> {topic.likeCount} Beğeni
                  </button>
                </div>

                {topic.mangaId && topic.mangaTitle && (
                  <button type="button" className="forum-manga-link" onClick={() => onOpenManga(topic.mangaId!)}>
                    {topic.mangaCover && <img src={mediaUrl(topic.mangaCover)} alt={topic.mangaTitle} />}
                    <div>
                      <small className="label">BAĞLI SERİ</small>
                      <div><strong>{topic.mangaTitle}</strong>{topic.chapterNumber ? ` · Bölüm ${topic.chapterNumber}` : ''}</div>
                    </div>
                  </button>
                )}

                {topic.isSpoiler && !spoilerRevealed ? (
                  <div className="forum-spoiler-gate">
                    <p>⚠️ Bu konu <strong>spoiler</strong> içeriyor.</p>
                    <button className="secondary" onClick={() => setSpoilerRevealed(true)}>
                      <Eye size={14} /> Spoiler içeriğini göster
                    </button>
                  </div>
                ) : (
                  <div className="forum-body">
                    {topic.isSpoiler && topic.spoilerAutoUnlocked && (
                      <small className="muted">✓ Bu bölümü okuduğun veya yetkili olduğun için spoiler otomatik açıldı.</small>
                    )}
                    <SpoilerText text={topic.body} />
                  </div>
                )}
              </>
            )}
          </article>

          <section className="community-panel stack">
            <h3 className="inline-title"><MessageSquare size={18} /> Yanıtlar ({topic.replies.length})</h3>
            {topic.replies.length === 0 ? (
              <p className="muted">Henüz yanıt yok. İlk yanıtı sen yaz!</p>
            ) : (
              <div className="stack">
                {topic.replies.map((reply) => {
                  const rBadge = roleLabel(reply.author.role)
                  const canEditReply = !!(user && (user.id === reply.author.id || isStaff(user)))
                  const isAccepted = topic.acceptedReplyId === reply.id
                  const isHidden = reply.isSpoiler && !replySpoilerOpen[reply.id] && user?.id !== reply.author.id
                  const isEditingThis = editingReplyId === reply.id

                  return (
                    <article key={reply.id} className={`comment forum-reply-card ${isAccepted ? 'forum-reply-accepted' : ''}`}>
                      <div className="friend-row">
                        <div className="inline-form">
                          <div className="avatar-mini" style={{ width: 32, height: 32, fontSize: 13 }}>
                            {reply.author.avatarUrl
                              ? <img src={mediaUrl(reply.author.avatarUrl)} alt={reply.author.username} />
                              : <span>{reply.author.username[0]?.toUpperCase()}</span>}
                          </div>
                          <div>
                            <button type="button" className="user-link" onClick={() => onOpenUser(reply.author.username)}>
                              <strong>@{reply.author.username}</strong>
                            </button>
                            {rBadge && <span className={`role-badge role-${reply.author.role}`}>{rBadge}</span>}
                            {isAccepted && (
                              <span className="forum-accepted-badge" style={{ marginLeft: 6 }}>
                                <CheckCircle2 size={11} /> En İyi Yanıt
                              </span>
                            )}
                            <small className="muted">
                              {' '}· {reply.author.title} · Sv. {reply.author.level} · {formatDate(reply.createdAt)}
                              {reply.updatedAt && <span className="forum-edited-tag"> · (düzenlendi)</span>}
                            </small>
                          </div>
                        </div>

                        <div className="inline-form">
                          <button
                            type="button"
                            className={`like-btn compact-btn ${reply.likedByMe ? 'liked' : ''}`}
                            onClick={() => void handleToggleReplyLike(reply.id)}
                            title="Yanıtı beğen">
                            <ThumbsUp size={12} /> {reply.likeCount}
                          </button>
                          {canManageTopic && (
                            <button
                              type="button"
                              className={`secondary compact-btn ${isAccepted ? 'selected' : ''}`}
                              disabled={busy}
                              onClick={() => void handleToggleAcceptReply(reply.id)}
                              title={isAccepted ? 'En iyi yanıt işaretini kaldır' : 'En İyi Yanıt seç'}>
                              <CheckCircle2 size={13} />
                            </button>
                          )}
                          {canEditReply && (
                            <>
                              <button
                                type="button"
                                className="secondary compact-btn"
                                disabled={busy}
                                onClick={() => {
                                  if (isEditingThis) {
                                    setEditingReplyId(null)
                                  } else {
                                    setEditingReplyId(reply.id)
                                    setEditReplyBody(reply.body)
                                    setEditReplySpoiler(reply.isSpoiler)
                                  }
                                }}
                                title="Yanıtı düzenle">
                                <Edit2 size={12} />
                              </button>
                              <button className="danger-btn compact-btn" disabled={busy} onClick={() => void handleDeleteReply(reply.id)}>
                                <Trash2 size={13} />
                              </button>
                            </>
                          )}
                        </div>
                      </div>

                      {isEditingThis ? (
                        <form className="stack" style={{ marginTop: 10 }} onSubmit={(e) => void handleSaveReplyEdit(reply.id, e)}>
                          <textarea rows={3} maxLength={2000} value={editReplyBody} onChange={(e) => setEditReplyBody(e.target.value)} required />
                          <div className="friend-row">
                            <label className="checkbox-inline">
                              <input type="checkbox" checked={editReplySpoiler} onChange={(e) => setEditReplySpoiler(e.target.checked)} />
                              <span>Spoiler içeriyor</span>
                            </label>
                            <div className="inline-form">
                              <button type="button" className="secondary compact-btn" onClick={() => setEditingReplyId(null)}>İptal</button>
                              <button className="primary compact-btn" disabled={busy}>Kaydet</button>
                            </div>
                          </div>
                        </form>
                      ) : isHidden ? (
                        <div className="forum-spoiler-gate" style={{ marginTop: 8 }}>
                          <small>⚠️ Bu yanıt spoiler içeriyor.</small>
                          <button className="secondary" onClick={() => setReplySpoilerOpen((p) => ({ ...p, [reply.id]: true }))}>
                            Göster
                          </button>
                        </div>
                      ) : (
                        <SpoilerText text={reply.body} />
                      )}
                    </article>
                  )
                })}
              </div>
            )}

            {topic.isLocked && !isStaff(user) ? (
              <p className="muted">🔒 Bu konu kilitlendiği için yeni yanıt eklenemiyor.</p>
            ) : user ? (
              <form className="stack" onSubmit={handleReplySubmit} style={{ paddingTop: 10, borderTop: '1px solid var(--border)' }}>
                <label>
                  Yanıtın
                  <textarea
                    rows={3}
                    maxLength={2000}
                    value={replyBody}
                    onChange={(e) => setReplyBody(e.target.value)}
                    placeholder="Düşüncelerini paylaş… Metin içi ||spoiler|| da kullanabilirsin (+5 liderlik puanı)."
                    required
                  />
                </label>
                <div className="friend-row">
                  <label className="checkbox-inline">
                    <input type="checkbox" checked={replySpoiler} onChange={(e) => setReplySpoiler(e.target.checked)} />
                    <span>Spoiler içeriyor</span>
                  </label>
                  <button className="primary" disabled={busy || !replyBody.trim()}>
                    {busy ? 'Gönderiliyor…' : 'Yanıt gönder'}
                  </button>
                </div>
              </form>
            ) : (
              <button className="secondary align-start" onClick={signIn}>Yanıt yazmak için giriş yap</button>
            )}
          </section>
        </>
      )}
    </section>
  )
}

export function Forum({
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
  const [category, setCategory] = useState('all')
  const [sort, setSort] = useState<ForumSort>('activity')
  const [search, setSearch] = useState('')
  const [data, setData] = useState<ForumListResponse | null>(null)
  const [page, setPage] = useState(1)
  const [loading, setLoading] = useState(true)
  const [loadingMore, setLoadingMore] = useState(false)
  const [selectedTopicId, setSelectedTopicId] = useState<number | null>(null)
  const [showNewModal, setShowNewModal] = useState(false)
  const [error, setError] = useState('')

  // New topic modal form
  const [newCategory, setNewCategory] = useState('dojo')
  const [newTitle, setNewTitle] = useState('')
  const [newBody, setNewBody] = useState('')
  const [newMangaId, setNewMangaId] = useState('')
  const [newChapter, setNewChapter] = useState('')
  const [newSpoiler, setNewSpoiler] = useState(false)
  const [newPinned, setNewPinned] = useState(false)
  const [creating, setCreating] = useState(false)
  const [createErr, setCreateErr] = useState('')

  async function loadTopics(targetPage = 1, append = false) {
    if (append) setLoadingMore(true)
    else setLoading(true)
    setError('')
    try {
      const params = new URLSearchParams({ sort, page: String(targetPage) })
      if (category !== 'all') params.set('category', category)
      if (search.trim()) params.set('q', search.trim())
      const res = await api<ForumListResponse>(`/forum/topics?${params.toString()}`)
      setPage(targetPage)
      setData((prev) => append && prev
        ? { categories: res.categories, topics: [...prev.topics, ...res.topics], hasMore: res.hasMore }
        : res)
    } catch (err) {
      setError(errorText(err))
    } finally {
      setLoading(false)
      setLoadingMore(false)
    }
  }

  useEffect(() => {
    const timer = window.setTimeout(() => { void loadTopics(1, false) }, 180)
    return () => window.clearTimeout(timer)
  }, [category, sort, search, user?.id])

  async function handleCreateTopic(event: FormEvent) {
    event.preventDefault()
    if (creating) return
    setCreating(true)
    setCreateErr('')
    try {
      const res = await api<{ id: number }>('/forum/topics', 'POST', {
        category: newCategory,
        title: newTitle,
        body: newBody,
        mangaId: newMangaId ? Number(newMangaId) : null,
        chapterNumber: newMangaId && newChapter ? Number(newChapter) : null,
        isSpoiler: newSpoiler,
        isPinned: newPinned,
      })
      setShowNewModal(false)
      setNewTitle('')
      setNewBody('')
      setNewMangaId('')
      setNewChapter('')
      setNewSpoiler(false)
      setNewPinned(false)
      await loadTopics()
      setSelectedTopicId(res.id)
    } catch (err) {
      setCreateErr(errorText(err))
    } finally {
      setCreating(false)
    }
  }

  if (selectedTopicId !== null) {
    return (
      <ForumTopicView
        topicId={selectedTopicId}
        categories={data?.categories ?? []}
        user={user}
        signIn={signIn}
        onBack={() => { setSelectedTopicId(null); void loadTopics() }}
        onOpenUser={onOpenUser}
        onOpenManga={onOpenManga}
        onDeleted={() => { setSelectedTopicId(null); void loadTopics() }}
      />
    )
  }

  const categories = data?.categories ?? []
  const allowedCreateCats = categories.filter((c) => !c.staffOnly || isStaff(user))

  return (
    <section className="stack">
      <div className="heading">
        <div>
          <p className="label">TOPLULUK MEYDANI</p>
          <h2 className="inline-title"><MessageSquare size={26} /> KAGE95 Forum</h2>
        </div>
        <div className="inline-form">
          {user ? (
            <button className="primary" onClick={() => setShowNewModal(true)}>
              <Plus size={15} /> Yeni Konu Aç
            </button>
          ) : (
            <button className="primary" onClick={signIn}>Konu açmak için giriş yap</button>
          )}
        </div>
      </div>

      {/* Kanji Category Grid */}
      {categories.length > 0 && (
        <div className="forum-cat-grid">
          <button
            className={`forum-cat-card ${category === 'all' ? 'selected' : ''}`}
            onClick={() => setCategory('all')}>
            <span className="forum-kanji">全</span>
            <div>
              <strong>Tüm Konular</strong>
              <small className="muted">{categories.reduce((s, c) => s + c.topicCount, 0)} konu</small>
            </div>
          </button>
          {categories.map((cat) => (
            <button
              key={cat.key}
              className={`forum-cat-card ${category === cat.key ? 'selected' : ''}`}
              onClick={() => setCategory(cat.key)}
              title={cat.description}>
              <span className="forum-kanji">{cat.kanji}</span>
              <div>
                <strong>{cat.name}</strong>
                <small className="muted">{cat.topicCount} konu</small>
              </div>
            </button>
          ))}
        </div>
      )}

      {/* Search & Sort Toolbar */}
      <div className="friend-row">
        <label className="search" style={{ marginLeft: 0, flex: '1 1 260px', maxWidth: 420 }}>
          <Search size={15} />
          <input value={search} onChange={(e) => setSearch(e.target.value)} placeholder="Forumda konu veya kelime ara…" />
        </label>
        <label className="sort-box">
          <ArrowUpDown size={14} />
          <select value={sort} onChange={(e) => setSort(e.target.value as ForumSort)}>
            <option value="activity">Son Aktivite</option>
            <option value="newest">En Yeni</option>
            <option value="popular">En Popüler</option>
          </select>
        </label>
      </div>

      {error && <p role="alert" className="error">{error}</p>}
      {loading && <p className="muted">Forum konuları yükleniyor…</p>}

      {!loading && data && (
        data.topics.length === 0 ? (
          <div className="empty">
            <h3>Bu kategoride henüz konu yok</h3>
            <p>İlk tartışmayı başlatan sen ol ve +5 liderlik puanı kazan!</p>
            {user
              ? <button onClick={() => setShowNewModal(true)}>İlk Konuyu Aç</button>
              : <button onClick={signIn}>Giriş yap</button>}
          </div>
        ) : (
          <div className="forum-topic-list">
            {data.topics.map((topic) => {
              const cat = categories.find((c) => c.key === topic.category)
              const badge = roleLabel(topic.author.role)
              return (
                <article
                  key={topic.id}
                  className={`community-panel forum-topic-card ${topic.isPinned ? 'pinned' : ''}`}
                  onClick={() => setSelectedTopicId(topic.id)}>
                  <div className="forum-topic-main">
                    <div className="inline-form">
                      {cat && <span className="forum-cat-badge"><span>{cat.kanji}</span> {cat.name}</span>}
                      {topic.isPinned && <span className="points-pill"><Pin size={11} /> Sabit</span>}
                      {topic.isLocked && <span className="role-badge role-admin"><Lock size={11} /> Kilitli</span>}
                      {topic.isSpoiler && <span className="role-badge role-moderator">SPOILER</span>}
                      {topic.acceptedReplyId && (
                        <span className="forum-accepted-badge"><CheckCircle2 size={11} /> En İyi Yanıt</span>
                      )}
                      {topic.mangaTitle && (
                        <span className="track-chip">
                          <BookOpen size={11} /> {topic.mangaTitle}{topic.chapterNumber ? ` · B.${topic.chapterNumber}` : ''}
                        </span>
                      )}
                    </div>
                    <h3 className="forum-topic-title">{topic.title}</h3>
                    <p className="muted forum-excerpt">
                      {topic.isSpoiler && !topic.spoilerAutoUnlocked
                        ? '⚠️ Spoiler içerikli konu — görmek için konuyu aç.'
                        : topic.excerpt}
                    </p>
                    <div className="inline-form forum-topic-meta">
                      <button
                        type="button"
                        className="user-link"
                        onClick={(e) => { e.stopPropagation(); onOpenUser(topic.author.username) }}>
                        <strong>@{topic.author.username}</strong>
                      </button>
                      {badge && <span className={`role-badge role-${topic.author.role}`}>{badge}</span>}
                      <small className="muted">
                        · {topic.author.title} (Sv.{topic.author.level}) · {formatDate(topic.lastActivityAt)}
                        {topic.updatedAt && <span className="forum-edited-tag"> · (düzenlendi)</span>}
                      </small>
                    </div>
                  </div>
                  <div className="forum-topic-stats">
                    <span title="Görüntülenme"><Eye size={14} /> {topic.viewCount}</span>
                    <span title="Yanıtlar"><MessageSquare size={14} /> {topic.replyCount}</span>
                    <span title="Beğeniler" className={topic.likedByMe ? 'liked-stat' : ''}><ThumbsUp size={14} /> {topic.likeCount}</span>
                  </div>
                </article>
              )
            })}
            {data.hasMore && (
              <button
                type="button"
                className="secondary"
                style={{ justifySelf: 'center' }}
                disabled={loadingMore}
                onClick={() => void loadTopics(page + 1, true)}>
                {loadingMore ? 'Yükleniyor…' : 'Daha fazla konu yükle'}
              </button>
            )}
          </div>
        )
      )}

      {showNewModal && (
        <Modal label="Yeni Forum Konusu" close={() => { if (!creating) setShowNewModal(false) }}>
          <form className="stack" onSubmit={handleCreateTopic}>
            <h2>Yeni Forum Konusu</h2>
            <div className="form-grid">
              <label>
                Kategori
                <select value={newCategory} onChange={(e) => setNewCategory(e.target.value)}>
                  {allowedCreateCats.map((c) => (
                    <option key={c.key} value={c.key}>{c.kanji} {c.name}</option>
                  ))}
                </select>
              </label>
              <label>
                Bağlı Manga (isteğe bağlı)
                <select value={newMangaId} onChange={(e) => setNewMangaId(e.target.value)}>
                  <option value="">Genel (seri bağlı değil)</option>
                  {mangas.map((m) => <option key={m.id} value={m.id}>{m.title}</option>)}
                </select>
              </label>
            </div>
            {newMangaId && (
              <label>
                Bölüm Numarası (isteğe bağlı — okuyanlar için spoiler otomatik açılır)
                <input type="number" step="0.5" min="0.5" value={newChapter} onChange={(e) => setNewChapter(e.target.value)} placeholder="Örn: 214" />
              </label>
            )}
            <label>
              Konu Başlığı
              <input value={newTitle} onChange={(e) => setNewTitle(e.target.value)} minLength={3} maxLength={120} placeholder="Konu başlığını yaz…" required />
            </label>
            <label>
              İçerik
              <textarea rows={5} value={newBody} onChange={(e) => setNewBody(e.target.value)} minLength={5} maxLength={3000}
                placeholder="Düşüncelerini, teorini veya önerini paylaş… Metin içi ||spoiler|| desteklenir." required />
            </label>
            <div className="inline-form">
              <label className="checkbox-inline">
                <input type="checkbox" checked={newSpoiler} onChange={(e) => setNewSpoiler(e.target.checked)} />
                <span>Bu konu spoiler içeriyor</span>
              </label>
              {isStaff(user) && (
                <label className="checkbox-inline">
                  <input type="checkbox" checked={newPinned} onChange={(e) => setNewPinned(e.target.checked)} />
                  <span>Konuyu üste sabitle (📌)</span>
                </label>
              )}
            </div>
            {createErr && <p role="alert" className="error">{createErr}</p>}
            <button className="primary align-start" disabled={creating}>
              {creating ? 'Yayınlanıyor…' : 'Konuyu Yayınla'}
            </button>
          </form>
        </Modal>
      )}
    </section>
  )
}
