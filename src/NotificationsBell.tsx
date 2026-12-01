import { useEffect, useRef, useState } from 'react'
import { Bell, CheckCheck } from 'lucide-react'
import { api, formatDate, type NotificationItem, type NotificationsResponse, type User } from './api'

function iconFor(type: string) {
  switch (type) {
    case 'friend_request':
    case 'friend_accepted': return '🤝'
    case 'message': return '💬'
    case 'comment_reply': return '↩️'
    case 'new_chapter': return '📖'
    case 'badge': return '🏅'
    case 'points': return '✨'
    case 'role': return '🛡️'
    case 'moderation': return '⚠️'
    default: return '🔔'
  }
}

export function NotificationsBell({
  user,
  onOpenManga,
  onOpenCommunity,
}: {
  user: User
  onOpenManga: (mangaId: number) => void
  onOpenCommunity: () => void
}) {
  const [open, setOpen] = useState(false)
  const [data, setData] = useState<NotificationsResponse>({ unreadCount: 0, items: [] })
  const ref = useRef<HTMLDivElement>(null)

  async function refresh() {
    try {
      setData(await api<NotificationsResponse>('/notifications'))
    } catch { /* ignore polling errors */ }
  }

  useEffect(() => {
    void refresh()
    const timer = window.setInterval(refresh, 20_000)
    return () => window.clearInterval(timer)
  }, [user.id])

  useEffect(() => {
    if (!open) return
    const onDocClick = (e: MouseEvent) => {
      if (ref.current && !ref.current.contains(e.target as Node)) setOpen(false)
    }
    document.addEventListener('mousedown', onDocClick)
    return () => document.removeEventListener('mousedown', onDocClick)
  }, [open])

  async function handleItemClick(item: NotificationItem) {
    if (!item.isRead) {
      await api(`/notifications/${item.id}/read`, 'PATCH').catch(() => {})
      setData((cur) => ({
        unreadCount: Math.max(0, cur.unreadCount - 1),
        items: cur.items.map((n) => (n.id === item.id ? { ...n, isRead: true } : n)),
      }))
    }
    setOpen(false)
    if (item.linkMangaId) onOpenManga(item.linkMangaId)
    else if (item.type === 'friend_request' || item.type === 'friend_accepted' || item.type === 'message') {
      onOpenCommunity()
    }
  }

  async function markAllRead() {
    await api('/notifications/read-all', 'POST').catch(() => {})
    setData((cur) => ({ unreadCount: 0, items: cur.items.map((n) => ({ ...n, isRead: true })) }))
  }

  return (
    <div className="notif-wrap" ref={ref}>
      <button
        className={`icon-pill ${open ? 'active' : ''}`}
        onClick={() => {
          const next = !open
          setOpen(next)
          if (next) void refresh()
        }}
        aria-label="Bildirimler"
        title="Bildirimler">
        <Bell size={17} />
        {data.unreadCount > 0 && <span className="notif-badge">{data.unreadCount > 9 ? '9+' : data.unreadCount}</span>}
      </button>

      {open && (
        <div className="notif-popover" role="region" aria-label="Bildirim listesi">
          <div className="friend-row notif-header">
            <strong>Bildirimler</strong>
            {data.unreadCount > 0 && (
              <button className="text-btn" onClick={() => void markAllRead()}>
                <CheckCheck size={14} /> Tümünü okundu yap
              </button>
            )}
          </div>
          {data.items.length === 0 ? (
            <p className="muted notif-empty">Henüz bildirimin yok.</p>
          ) : (
            <div className="notif-list">
              {data.items.map((item) => (
                <button
                  key={item.id}
                  className={`notif-item ${item.isRead ? '' : 'unread'}`}
                  onClick={() => void handleItemClick(item)}>
                  <span className="notif-ico">{iconFor(item.type)}</span>
                  <div className="notif-copy">
                    <strong>{item.title}</strong>
                    <p>{item.body}</p>
                    <small className="muted">{formatDate(item.createdAt)}</small>
                  </div>
                </button>
              ))}
            </div>
          )}
        </div>
      )}
    </div>
  )
}
