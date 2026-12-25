import { useEffect, useRef, useState, type FormEvent, type ReactNode } from 'react'
import { X } from 'lucide-react'
import { api, errorText, setTabToken, type User } from './api'

export function Modal({ children, label, close, className = '' }: {
  children: ReactNode; label: string; close: () => void; className?: string
}) {
  const ref = useRef<HTMLDialogElement>(null)
  useEffect(() => {
    const dialog = ref.current
    dialog?.showModal()
    return () => dialog?.close()
  }, [])
  return (
    <dialog ref={ref} className={`modal-content ${className}`} aria-label={label}
      onCancel={(event) => { event.preventDefault(); close() }}
      onClick={(event) => { if (event.target === event.currentTarget) close() }}>
      <div className="dialog-body">
        <button className="close" type="button" onClick={close} aria-label="Kapat"><X size={20} /></button>
        {children}
      </div>
    </dialog>
  )
}

export function Account({
  close,
  signedIn,
  initialRegister = false,
  initialApplyAsAuthor = false,
}: {
  close: () => void
  signedIn: (user: User) => Promise<void>
  initialRegister?: boolean
  initialApplyAsAuthor?: boolean
}) {
  const [register, setRegister] = useState(initialRegister)
  const [applyAsAuthor, setApplyAsAuthor] = useState(initialApplyAsAuthor)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const label = register ? 'Kayıt ol' : 'Giriş yap'

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setBusy(true)
    setError('')
    try {
      const raw = Object.fromEntries(new FormData(event.currentTarget))
      const body = register
        ? {
            firstName: String(raw.firstName ?? ''),
            lastName: String(raw.lastName ?? ''),
            email: String(raw.email ?? ''),
            username: String(raw.username ?? ''),
            password: String(raw.password ?? ''),
            applyAsAuthor,
            applicationMessage: applyAsAuthor ? String(raw.applicationMessage ?? '') : null,
            portfolioUrl: applyAsAuthor ? (String(raw.portfolioUrl ?? '').trim() || null) : null,
          }
        : raw
      const { user, token } = await api<{ user: User; token?: string | null }>(register ? '/auth/register' : '/auth/login', 'POST', body)
      if (token) setTabToken(token)
      await signedIn(user)
    } catch (error) {
      setError(errorText(error))
    } finally {
      setBusy(false)
    }
  }

  return (
    <Modal label={label} close={() => { if (!busy) close() }} className="account-dialog">
      <h2>{label}</h2>
      <form key={label} className="stack" onSubmit={submit}>
        {register ? <>
          <div className="form-grid">
            <label>Ad<input name="firstName" autoComplete="given-name" maxLength={60} required /></label>
            <label>Soyad<input name="lastName" autoComplete="family-name" maxLength={60} required /></label>
          </div>
          <label>E-posta<input name="email" type="email" autoComplete="email" maxLength={254} required /></label>
          <label>Kullanıcı adı<input name="username" autoComplete="username" minLength={3} maxLength={24}
            pattern="[a-zA-Z0-9_]{3,24}" required /><small>3–24 harf, rakam veya alt çizgi</small></label>
        </> : <label>E-posta veya kullanıcı adı<input name="login" autoComplete="username" maxLength={254} required /></label>}
        <label>Şifre<input name="password" type="password" autoComplete={register ? 'new-password' : 'current-password'}
          minLength={register ? 10 : undefined} maxLength={128} required />
          {register && <small>En az 10 karakter</small>}
        </label>
        {register && (
          <div className="author-apply-box stack">
            <label className="author-apply-toggle">
              <input
                type="checkbox"
                checked={applyAsAuthor}
                onChange={(e) => setApplyAsAuthor(e.target.checked)}
              />
              <span>
                <strong>Yazar olarak başvurmak istiyorum</strong>
                <small className="muted">Hesabın hemen açılır; onaylanınca manga ve bölüm ekleyebilirsin.</small>
              </span>
            </label>
            {applyAsAuthor && (
              <>
                <label>
                  Başvuru notu / kendini tanıt
                  <textarea
                    name="applicationMessage"
                    minLength={10}
                    maxLength={600}
                    rows={3}
                    placeholder="Çizim/çeviri/hikâye tecrüben ve KAGE95'te neler paylaşmak istediğin…"
                    required
                  />
                  <small>10–600 karakter</small>
                </label>
                <label>
                  Portföy / örnek çalışma linki (isteğe bağlı)
                  <input
                    name="portfolioUrl"
                    type="url"
                    maxLength={300}
                    placeholder="https://..."
                  />
                </label>
              </>
            )}
          </div>
        )}
        {error && <p role="alert" className="error">{error}</p>}
        <button type="submit" className="primary" disabled={busy}>
          {busy ? 'Bekle…' : register && applyAsAuthor ? 'Kayıt ol ve Başvur' : label}
        </button>
      </form>
      <button type="button" className="secondary account-switch" disabled={busy}
        onClick={() => { setRegister(!register); setError('') }}>{register ? 'Giriş yap' : 'Hesap oluştur'}</button>
    </Modal>
  )
}
