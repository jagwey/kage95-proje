import { useEffect, useState, type FormEvent } from 'react'
import { CheckCircle, ChevronLeft, ChevronRight, Columns2, Rows3, ThumbsUp, Trash2, X } from 'lucide-react'
import { SpoilerText } from './Discussion'
import {
  api,
  errorText,
  formatDate,
  isStaff,
  mediaUrl,
  roleLabel,
  type ChapterDetail,
  type Comment as CommentItem,
  type LikeToggleResult,
  type User,
} from './api'

type ReadMode = 'webtoon' | 'single'

export function Reader({
  chapterId,
  user,
  onSelectChapter,
  onCompleted,
  onOpenUser,
  onClose,
}: {
  chapterId: number
  user: User | null
  onSelectChapter: (id: number) => void
  onCompleted: () => void
  onOpenUser: (username: string) => void
  onClose: () => void
}) {
  const [chapter, setChapter] = useState<ChapterDetail | null>(null)
  const [mode, setMode] = useState<ReadMode>('webtoon')
  const [pageIdx, setPageIdx] = useState(0)
  const [comments, setComments] = useState<CommentItem[]>([])
  const [commentText, setCommentText] = useState('')
  const [posting, setPosting] = useState(false)
  const [loading, setLoading] = useState(true)
  const [completing, setCompleting] = useState(false)
  const [completed, setCompleted] = useState(false)
  const [error, setError] = useState('')

  async function loadComments(id: number) {
    try {
      setComments(await api<CommentItem[]>(`/chapters/${id}/comments`))
    } catch { /* ignore */ }
  }

  useEffect(() => {
    let active = true
    setLoading(true)
    setCompleted(false)
    setPageIdx(0)
    setError('')
    Promise.all([
      api<ChapterDetail>(`/chapters/${chapterId}`),
      api<CommentItem[]>(`/chapters/${chapterId}/comments`).catch(() => [] as CommentItem[]),
    ])
      .then(([res, chComments]) => {
        if (active) {
          setChapter(res)
          setComments(chComments)
        }
      })
      .catch((err) => { if (active) setError(errorText(err)) })
      .finally(() => { if (active) setLoading(false) })
    return () => { active = false }
  }, [chapterId])

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if ((e.target as HTMLElement)?.tagName === 'TEXTAREA' || (e.target as HTMLElement)?.tagName === 'INPUT') return
      if (e.key === 'Escape') { onClose(); return }
      if (!chapter) return
      if (e.key === 'ArrowRight') {
        if (mode === 'single' && pageIdx < chapter.pages.length - 1) setPageIdx((i) => i + 1)
        else if (chapter.nextChapterId) onSelectChapter(chapter.nextChapterId)
      } else if (e.key === 'ArrowLeft') {
        if (mode === 'single' && pageIdx > 0) setPageIdx((i) => i - 1)
        else if (chapter.previousChapterId) onSelectChapter(chapter.previousChapterId)
      }
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [chapter, mode, pageIdx, onClose, onSelectChapter])

  async function markComplete() {
    if (!chapter || !user || completing) return
    setCompleting(true)
    setError('')
    try {
      await api(`/chapters/${chapter.id}/complete`, 'POST')
      setCompleted(true)
      onCompleted()
    } catch (err) {
      setError(errorText(err))
    } finally {
      setCompleting(false)
    }
  }

  async function postChapterComment(event: FormEvent) {
    event.preventDefault()
    if (!chapter || !commentText.trim() || posting) return
    setPosting(true)
    setError('')
    try {
      await api(`/chapters/${chapter.id}/comments`, 'POST', { body: commentText })
      setCommentText('')
      await loadComments(chapter.id)
    } catch (err) {
      setError(errorText(err))
    } finally {
      setPosting(false)
    }
  }

  async function toggleLike(commentId: number) {
    if (!user) return
    try {
      const res = await api<LikeToggleResult>(`/comments/${commentId}/like`, 'POST')
      setComments((cur) => cur.map((c) => c.id === commentId ? { ...c, likedByMe: res.liked, likeCount: res.likeCount } : c))
    } catch { /* ignore */ }
  }

  async function deleteComment(commentId: number) {
    if (!chapter) return
    try {
      await api(`/comments/${commentId}`, 'DELETE')
      await loadComments(chapter.id)
    } catch (err) {
      setError(errorText(err))
    }
  }

  const singlePage = chapter?.pages[pageIdx]

  return (
    <div className="reader-overlay" role="dialog" aria-label="Manga okuyucu">
      <div className="reader-bar">
        <div>
          <p className="label">{chapter?.mangaTitle ?? 'MANGA OKUYUCU'}</p>
          <strong>{chapter ? `Bölüm ${chapter.chapterNumber} · ${chapter.title}` : 'Yükleniyor…'}</strong>
        </div>
        <div className="inline-form">
          <div className="mode-toggle" role="group" aria-label="Okuma modu">
            <button className={mode === 'webtoon' ? 'selected' : ''} onClick={() => setMode('webtoon')} title="Dikey Webtoon Modu">
              <Rows3 size={15} /> Dikey
            </button>
            <button className={mode === 'single' ? 'selected' : ''} onClick={() => setMode('single')} title="Tek Sayfa Modu">
              <Columns2 size={15} /> Tek Sayfa
            </button>
          </div>
          {chapter?.previousChapterId && (
            <button className="secondary" onClick={() => onSelectChapter(chapter.previousChapterId!)}>
              <ChevronLeft size={16} /> Önceki
            </button>
          )}
          {chapter?.nextChapterId && (
            <button className="secondary" onClick={() => onSelectChapter(chapter.nextChapterId!)}>
              Sonraki <ChevronRight size={16} />
            </button>
          )}
          {user && chapter && (
            <button className="primary" disabled={completing || completed} onClick={() => void markComplete()}>
              <CheckCircle size={16} /> {completed ? 'Tamamlandı' : completing ? 'Kaydediliyor…' : 'Tamamla (+10p)'}
            </button>
          )}
          <button className="secondary" onClick={onClose} aria-label="Okuyucuyu kapat">
            <X size={16} /> Kapat
          </button>
        </div>
      </div>

      <div className="reader-body">
        {error && <p role="alert" className="error">{error}</p>}
        {loading && <p role="status" className="muted">Bölüm sayfaları yükleniyor…</p>}
        {!loading && chapter && chapter.pages.length === 0 && (
          <p className="muted">Bu bölümde henüz sayfa görseli yok.</p>
        )}

        {!loading && chapter && chapter.pages.length > 0 && (
          mode === 'webtoon' ? (
            chapter.pages.map((page) => (
              <figure key={page.id} className="reader-page">
                <img src={mediaUrl(page.imageUrl)} alt={`${chapter.title} · Sayfa ${page.pageNumber}`} />
                <figcaption className="muted">Sayfa {page.pageNumber} / {chapter.pages.length}</figcaption>
              </figure>
            ))
          ) : (
            singlePage && (
              <div className="stack">
                <figure className="reader-page">
                  <img
                    src={mediaUrl(singlePage.imageUrl)}
                    alt={`${chapter.title} · Sayfa ${singlePage.pageNumber}`}
                    style={{ cursor: 'pointer' }}
                    onClick={() => {
                      if (pageIdx < chapter.pages.length - 1) setPageIdx((i) => i + 1)
                    }}
                  />
                  <figcaption className="muted">
                    Sayfa {pageIdx + 1} / {chapter.pages.length} · (Klavye ← / → ile geçebilirsin)
                  </figcaption>
                </figure>
                <div className="reader-footer inline-form">
                  <button className="secondary" disabled={pageIdx === 0} onClick={() => setPageIdx((i) => i - 1)}>
                    <ChevronLeft size={15} /> Önceki Sayfa
                  </button>
                  <button className="secondary" disabled={pageIdx >= chapter.pages.length - 1} onClick={() => setPageIdx((i) => i + 1)}>
                    Sonraki Sayfa <ChevronRight size={15} />
                  </button>
                </div>
              </div>
            )
          )
        )}

        {!loading && chapter && (
          <>
            <div className="reader-footer inline-form">
              {chapter.previousChapterId && (
                <button className="secondary" onClick={() => onSelectChapter(chapter.previousChapterId!)}>
                  <ChevronLeft size={16} /> Önceki Bölüm
                </button>
              )}
              {user && (
                <button className="primary" disabled={completing || completed} onClick={() => void markComplete()}>
                  <CheckCircle size={16} /> {completed ? 'Okundu olarak işaretlendi' : 'Bölümü Bitirdim (+10 puan)'}
                </button>
              )}
              {chapter.nextChapterId && (
                <button className="secondary" onClick={() => onSelectChapter(chapter.nextChapterId!)}>
                  Sonraki Bölüm <ChevronRight size={16} />
                </button>
              )}
            </div>

            <section className="community-panel stack">
              <h3>Bölüm Yorumları ({comments.length})</h3>
              {user ? (
                <form className="stack" onSubmit={postChapterComment}>
                  <textarea
                    rows={2}
                    maxLength={1000}
                    value={commentText}
                    onChange={(e) => setCommentText(e.target.value)}
                    placeholder="Bu bölüm hakkında ne düşündün? Spoiler için ||metin|| kullanabilirsin..."
                    required
                  />
                  <button className="primary align-start" disabled={posting || !commentText.trim()}>
                    {posting ? 'Gönderiliyor…' : 'Bölüm yorumu gönder'}
                  </button>
                </form>
              ) : (
                <p className="muted">Bölüme yorum yazmak için giriş yap.</p>
              )}

              {comments.length === 0 ? (
                <p className="muted">Bu bölümde henüz yorum yok.</p>
              ) : (
                comments.map((c) => {
                  const badge = roleLabel(c.role)
                  const canDelete = user && (user.id === c.userId || isStaff(user))
                  return (
                    <article key={c.id} className="comment">
                      <div className="friend-row">
                        <div className="inline-form">
                          <button type="button" className="user-link" onClick={() => { onClose(); onOpenUser(c.username) }}>
                            <strong>@{c.username}</strong>
                          </button>
                          {badge && <span className={`role-badge role-${c.role}`}>{badge}</span>}
                          <time dateTime={c.createdAt}>{formatDate(c.createdAt)}</time>
                        </div>
                        <div className="inline-form">
                          <button type="button" className={`like-btn ${c.likedByMe ? 'liked' : ''}`} onClick={() => void toggleLike(c.id)}>
                            <ThumbsUp size={13} /> {c.likeCount > 0 ? c.likeCount : ''}
                          </button>
                          {canDelete && (
                            <button type="button" className="danger-btn compact-btn" onClick={() => void deleteComment(c.id)}>
                              <Trash2 size={13} />
                            </button>
                          )}
                        </div>
                      </div>
                      <SpoilerText text={c.body} />
                    </article>
                  )
                })
              )}
            </section>
          </>
        )}
      </div>
    </div>
  )
}
