import { useEffect, useRef, useState } from 'react'
import { Check, ChevronDown, LogOut, UserPlus, Users } from 'lucide-react'
import { mediaUrl, roleLabel, type SavedAccount } from './api'

export function AccountSwitcher({
  accounts,
  busy,
  onSwitch,
  onAddAccount,
  onLogout,
}: {
  accounts: SavedAccount[]
  busy: boolean
  onSwitch: (userId: number) => void
  onAddAccount: () => void
  onLogout: () => void
}) {
  const [open, setOpen] = useState(false)
  const rootRef = useRef<HTMLDivElement>(null)

  useEffect(() => {
    if (!open) return
    function handleOutside(event: MouseEvent) {
      if (rootRef.current && !rootRef.current.contains(event.target as Node)) {
        setOpen(false)
      }
    }
    function handleEscape(event: KeyboardEvent) {
      if (event.key === 'Escape') setOpen(false)
    }
    document.addEventListener('mousedown', handleOutside)
    document.addEventListener('keydown', handleEscape)
    return () => {
      document.removeEventListener('mousedown', handleOutside)
      document.removeEventListener('keydown', handleEscape)
    }
  }, [open])

  const otherCount = accounts.filter((a) => !a.active).length

  return (
    <div className="account-switcher" ref={rootRef}>
      <button
        type="button"
        className="secondary account-switcher-trigger"
        disabled={busy}
        aria-expanded={open}
        aria-haspopup="menu"
        title="Hesap değiştir veya başka hesap ekle"
        onClick={() => setOpen((v) => !v)}>
        <Users size={15} />
        {otherCount > 0 && <span className="account-switcher-badge">{accounts.length}</span>}
        <ChevronDown size={14} />
      </button>
      {open && (
        <div className="account-switcher-menu" role="menu" aria-label="Kayıtlı hesaplar">
          <div className="account-switcher-header">
            <span>Tarayıcıdaki hesaplar</span>
            <small className="muted">{accounts.length} / 5</small>
          </div>
          <div className="account-switcher-list">
            {accounts.map((acc) => {
              const badge = roleLabel(acc.role)
              return (
                <button
                  key={acc.id}
                  type="button"
                  role="menuitem"
                  className={`account-switcher-item ${acc.active ? 'active' : ''}`}
                  disabled={busy || acc.active}
                  onClick={() => {
                    setOpen(false)
                    onSwitch(acc.id)
                  }}>
                  <span className="user-pill-dot">
                    {acc.avatarUrl
                      ? <img src={mediaUrl(acc.avatarUrl)} alt={acc.username} />
                      : acc.username[0]?.toUpperCase()}
                  </span>
                  <span className="account-switcher-info">
                    <strong>@{acc.username}</strong>
                    <small className="muted">
                      {acc.firstName} {acc.lastName}
                      {badge ? ` · ${badge}` : ''}
                    </small>
                  </span>
                  {acc.active && <Check size={15} className="account-switcher-check" />}
                </button>
              )
            })}
          </div>
          <div className="account-switcher-actions">
            <button
              type="button"
              role="menuitem"
              className="account-switcher-action"
              disabled={busy || accounts.length >= 5}
              onClick={() => {
                setOpen(false)
                onAddAccount()
              }}>
              <UserPlus size={15} />
              <span>Başka hesap ekle</span>
            </button>
            <button
              type="button"
              role="menuitem"
              className="account-switcher-action danger"
              disabled={busy}
              onClick={() => {
                setOpen(false)
                onLogout()
              }}>
              <LogOut size={15} />
              <span>Aktif hesaptan çık</span>
            </button>
          </div>
        </div>
      )}
    </div>
  )
}
