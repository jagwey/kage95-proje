import { useEffect, useState, type FormEvent } from 'react'
import { CornerDownRight, ThumbsUp, Trash2 } from 'lucide-react'
import {
  api,
  errorText,
  formatDate,
  isStaff,
  roleLabel,
  type Comment as CommentItem,
  type Discussion as DiscussionData,
  type LikeToggleResult,
  type User,
} from './api'

/** Metin içindeki ||gizli spoiler|| bölümlerini tıklanınca açılan etiketlere çevirir. */
export function SpoilerText({ text }: { text: string }) {
  const [revealed, setRevealed] = useState<Record<number, boolean>>({})
  const parts = text.split(/(\|\|.+?\|\|)/gs)
  return (
    <p>
      {parts.map((part, idx) => {
        if (part.startsWith('||') && part.endsWith('||') && part.length > 4) {
          const isOpen = !!revealed[idx]
          return (
            <button
              key={idx}
              type="button"
              className={`spoiler-chip ${isOpen ? 'open' : ''}`}
              onClick={() => setRevealed((prev) => ({ ...prev, [idx]: !prev[idx] }))}
              title={isOpen ? 'Gizle' : 'Spoilerı görmek için tıkla'}>
              {part.slice(2, -2)}
            </button>
          )
        }
        return <span key={idx}>{part}</span>
      })}
    </p>
  )
}

export function Discussion({
  mangaId,
  user,
  signIn,
  ratingChanged,
  onOpenUser,
}: {
  mangaId: number
  user: User | null
  signIn: () => void
  ratingChanged: () => void
  onOpenUser: (username: string) => void
}) {
  const [data, setData] = useState<DiscussionData | null>(null)
  const [score, setScore] = useState('')
  const [comment, setComment] = useState('')
  const [replyTo, setReplyTo] = useState<CommentItem | null>(null)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const path = `/mangas/${mangaId}`

  useEffect(() => {
    let active = true
    api<DiscussionData>(path + '/discussion').then((result) => {
      if (active) {
        setData(result)
        setScore(result.rating.mine?.toString() ?? '')
      }
    }).catch((error) => { if (active) setError(errorText(error)) })
    return () => { active = false }
  }, [path])

  async function act(action: () => Promise<void>) {
    setBusy(true)
    setError('')
    try { await action() } catch (error) { setError(errorText(error)) } finally { setBusy(false) }
  }

  function saveRating(event: FormEvent) {
    event.preventDefault()
    void act(async () => {
      await api(path + '/rating', 'PUT', { score: Number(score) })
      ratingChanged()
      setData(await api<DiscussionData>(path + '/discussion'))
    })
  }

  function postComment(event: FormEvent) {
    event.preventDefault()
    void act(async () => {
      await api(path + '/comments', 'POST', { body: comment, parentId: replyTo?.id ?? null })
      setComment('')
      setReplyTo(null)
      setData(await api<DiscussionData>(path + '/discussion'))
    })
  }

  function deleteComment(commentId: number) {
    void act(async () => {
      await api(`/comments/${commentId}`, 'DELETE')
      setData(await api<DiscussionData>(path + '/discussion'))
    })
  }

  async function toggleLike(commentId: number) {
    if (!user) { signIn(); return }
    try {
      const res = await api<LikeToggleResult>(`/comments/${commentId}/like`, 'POST')
      setData((cur) => cur ? {
        ...cur,
        comments: cur.comments.map((c) => c.id === commentId ? { ...c, likedByMe: res.liked, likeCount: res.likeCount } : c),
      } : cur)
    } catch (err) {
      setError(errorText(err))
    }
  }

  const allComments = data?.comments ?? []
  const topLevel = allComments.filter((c) => !c.parentId || !allComments.some((p) => p.id === c.parentId))
  const repliesByParent = new Map<number, CommentItem[]>()
  allComments.forEach((c) => {
    if (c.parentId) {
      const list = repliesByParent.get(c.parentId) ?? []
      list.push(c)
      repliesByParent.set(c.parentId, list)
    }
  })

  function renderComment(item: CommentItem, isReply = false) {
    const badge = roleLabel(item.role)
    const canDelete = user && (user.id === item.userId || isStaff(user))
    const replies = [...(repliesByParent.get(item.id) ?? [])].reverse()

    return (
      <article className={`comment ${isReply ? 'comment-reply' : ''}`} key={item.id}>
        <div className="friend-row">
          <div className="inline-form">
            <button type="button" className="user-link" onClick={() => onOpenUser(item.username)}>
              <strong>@{item.username}</strong>
            </button>
            {badge && <span className={`role-badge role-${item.role}`}>{badge}</span>}
            <time dateTime={item.createdAt}>{formatDate(item.createdAt)}</time>
          </div>
          <div className="inline-form">
            <button
              type="button"
              className={`like-btn ${item.likedByMe ? 'liked' : ''}`}
              onClick={() => void toggleLike(item.id)}>
              <ThumbsUp size={13} /> {item.likeCount > 0 ? item.likeCount : ''}
            </button>
            {user && !isReply && (
              <button type="button" className="text-btn" onClick={() => setReplyTo(item)}>
                <CornerDownRight size={13} /> Yanıtla
              </button>
            )}
            {canDelete && (
              <button type="button" className="danger-btn compact-btn" disabled={busy} onClick={() => deleteComment(item.id)} aria-label="Yorumu sil">
                <Trash2 size={13} />
              </button>
            )}
          </div>
        </div>
        <SpoilerText text={item.body} />
        {replies.length > 0 && (
          <div className="replies-thread">
            {replies.map((r) => renderComment(r, true))}
          </div>
        )}
      </article>
    )
  }

  return (
    <section className="discussion stack">
      <h3>Puan ve yorumlar</h3>
      {data && <div className="muted">{data.rating.average === null
        ? 'Henüz topluluk puanı yok.'
        : `${data.rating.average.toLocaleString('tr-TR')} / 10 · ${data.rating.count} oy`}</div>}
      {user ? <>
        <form className="inline-form" onSubmit={saveRating}>
          <label htmlFor="score">Puanın</label>
          <select id="score" required value={score} onChange={(event) => setScore(event.target.value)}>
            <option value="">Seç</option>
            {Array.from({ length: 10 }, (_, index) => index + 1).map((value) => <option key={value}>{value}</option>)}
          </select>
          <button className="secondary" disabled={busy || !data}>Puanı kaydet</button>
        </form>
        <form className="stack" onSubmit={postComment}>
          {replyTo && (
            <div className="replying-banner friend-row">
              <span><strong>@{replyTo.username}</strong> kullanıcısına yanıt veriyorsun</span>
              <button type="button" className="text-btn" onClick={() => setReplyTo(null)}>İptal</button>
            </div>
          )}
          <label>
            Yorumun
            <textarea value={comment} onChange={(event) => setComment(event.target.value)}
              rows={3} maxLength={1000}
              placeholder="Yorum yaz… Spoiler gizlemek için ||spoiler metni|| kullanabilirsin (+5 liderlik puanı)." required />
          </label>
          <button className="primary align-start" disabled={busy || !comment.trim()}>
            {replyTo ? 'Yanıtı gönder' : 'Yorum gönder'}
          </button>
        </form>
      </> : <button className="secondary align-start" onClick={signIn}>Yorum ve puan için giriş yap</button>}
      {error && <p role="alert" className="error">{error}</p>}
      {!data && !error && <p role="status" className="muted">Yorumlar yükleniyor…</p>}
      {topLevel.length === 0 && data && <p className="muted">Henüz yorum yok.</p>}
      {topLevel.map((item) => renderComment(item))}
      {data?.hasMore && <button className="secondary align-start" disabled={busy} onClick={() => void act(async () => {
        const older = await api<DiscussionData>(`${path}/discussion?before=${data.comments.at(-1)?.id}`)
        setData({ ...older, comments: [...data.comments, ...older.comments] })
      })}>Önceki yorumları yükle</button>}
    </section>
  )
}
