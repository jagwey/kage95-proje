import { useEffect, useMemo, useState } from 'react'
import { ArrowUpDown, BookOpen, Eye, Heart, Layers, Megaphone, MessageSquare, Search, Shield, Sparkles, Star, Trophy, X } from 'lucide-react'
import { Account, Modal } from './Account'
import { AccountSwitcher } from './AccountSwitcher'
import { Admin } from './Admin'
import { Collections } from './Collections'
import { Community } from './Community'
import { Discussion } from './Discussion'
import { Forum } from './Forum'
import { Leaderboard } from './Leaderboard'
import { NotificationsBell } from './NotificationsBell'
import { Profile } from './Profile'
import { PublicProfileModal } from './PublicProfileModal'
import { Reader } from './Reader'
import {
  api,
  canManageCatalog,
  clearTabToken,
  errorText,
  mediaUrl,
  readingStatusLabels,
  roleLabel,
  setTabToken,
  subscribePoints,
  type ApplicationRole,
  type ChapterSummary,
  type MangaSort,
  type ReadingListItem,
  type ReadingStatus,
  type RecommendedManga,
  type SavedAccount,
  type SiteAnnouncement,
  type User,
} from './api'
import { demoMangas, type Manga } from './data'

type Page = 'all' | 'favorites' | 'reading' | 'collections' | 'forum' | 'leaderboard' | 'community' | 'profile' | 'admin'
const demo = import.meta.env.MODE === 'pages'
const guestKey = 'kage95-favorites'

function readGuestFavorites(): number[] {
  try {
    const saved = JSON.parse(localStorage.getItem(guestKey) ?? '[]')
    return Array.isArray(saved) ? [...new Set(saved.filter((id) => Number.isInteger(id) && id > 0 && id <= 4294967295))] : []
  } catch {
    return []
  }
}

function App() {
  const [page, setPage] = useState<Page>('all')
  const [query, setQuery] = useState('')
  const [selectedGenres, setSelectedGenres] = useState<string[]>([])
  const [sortBy, setSortBy] = useState<MangaSort>('default')
  const [readingFilter, setReadingFilter] = useState<'all' | ReadingStatus>('all')
  const [selectedId, setSelectedId] = useState<number | null>(null)
  const [activeChapterId, setActiveChapterId] = useState<number | null>(null)
  const [viewingUsername, setViewingUsername] = useState<string | null>(null)
  const [share, setShare] = useState<Manga | null>(null)
  const [mangas, setMangas] = useState<Manga[]>(demo ? demoMangas : [])
  const [readingList, setReadingList] = useState<ReadingListItem[]>([])
  const [selectedChapters, setSelectedChapters] = useState<ChapterSummary[]>([])
  const [loadingChapters, setLoadingChapters] = useState(false)
  const [readingDraftStatus, setReadingDraftStatus] = useState<ReadingStatus>('reading')
  const [readingDraftChapter, setReadingDraftChapter] = useState('1')
  const [savingReading, setSavingReading] = useState(false)
  const [announcements, setAnnouncements] = useState<SiteAnnouncement[]>([])
  const [dismissedAnnouncementIds, setDismissedAnnouncementIds] = useState<number[]>(() => {
    try {
      const raw = JSON.parse(sessionStorage.getItem('kage95-dismissed-banners') ?? '[]')
      return Array.isArray(raw) ? raw.filter((n) => Number.isInteger(n)) : []
    } catch {
      return []
    }
  })
  const [recommendations, setRecommendations] = useState<RecommendedManga[]>([])

  const [loading, setLoading] = useState(!demo)
  const [catalogError, setCatalogError] = useState('')
  const [error, setError] = useState('')
  const [toastPoints, setToastPoints] = useState<number | null>(null)
  const [showAccount, setShowAccount] = useState(false)
  const [accountOptions, setAccountOptions] = useState<{ register?: boolean; applyAsAuthor?: boolean }>({})
  const [scrollToApps, setScrollToApps] = useState(false)
  const [preferredAppRole, setPreferredAppRole] = useState<ApplicationRole>('author')
  const [checkingSession, setCheckingSession] = useState(!demo)
  const [savingAccount, setSavingAccount] = useState(false)
  const [savingFavorite, setSavingFavorite] = useState(false)
  const [account, setAccount] = useState<{ user: User; favorites: number[] | null } | null>(null)
  const [savedAccounts, setSavedAccounts] = useState<SavedAccount[]>([])
  const [guestFavorites, setGuestFavorites] = useState(readGuestFavorites)

  const user = account?.user ?? null
  const favorites = account ? account.favorites ?? [] : guestFavorites
  const selected = mangas.find((manga) => manga.id === selectedId)
  const selectedReading = selected ? readingList.find((r) => r.mangaId === selected.id) : undefined
  const genres = useMemo(() => [...new Set(mangas.flatMap((manga) => manga.genres))], [mangas])

  useEffect(() => {
    let timer: number | undefined
    return subscribePoints((pts) => {
      setToastPoints(pts)
      if (timer) window.clearTimeout(timer)
      timer = window.setTimeout(() => setToastPoints(null), 3200)
    })
  }, [])

  useEffect(() => {
    try { localStorage.setItem(guestKey, JSON.stringify(guestFavorites)) } catch { /* Storage may be disabled. */ }
  }, [guestFavorites])

  useEffect(() => {
    if (demo) return
    void refreshCatalog()
    void refreshAnnouncements()
    void refreshRecommendations()
    void refreshSavedAccounts()
    let active = true
    api<{ user: User | null }>('/auth/me').then(async ({ user }) => {
      if (active && user) {
        setAccount({ user, favorites: null })
        const [favs, rlist] = await Promise.all([
          fetchAccountFavorites(),
          api<ReadingListItem[]>('/reading-list').catch(() => [] as ReadingListItem[]),
        ])
        if (active) {
          setAccount({ user, favorites: favs })
          setReadingList(rlist)
          void refreshRecommendations()
        }
      }
    }).catch((error) => { if (active) setError(errorText(error)) })
      .finally(() => { if (active) setCheckingSession(false) })
    return () => { active = false }
  }, [])

  useEffect(() => {
    if (!selected || demo) {
      setSelectedChapters([])
      return
    }
    const existing = readingList.find((r) => r.mangaId === selected.id)
    setReadingDraftStatus(existing?.status ?? 'reading')
    setReadingDraftChapter(String(existing?.currentChapter ?? 1))

    let active = true
    setLoadingChapters(true)
    api<ChapterSummary[]>(`/mangas/${selected.id}/chapters`)
      .then((list) => { if (active) setSelectedChapters(list) })
      .catch(() => { if (active) setSelectedChapters([]) })
      .finally(() => { if (active) setLoadingChapters(false) })
    return () => { active = false }
  }, [selected?.id])

  async function refreshCatalog() {
    setCatalogError('')
    try { setMangas(await api<Manga[]>('/mangas')) } catch (error) {
      setCatalogError(errorText(error))
    } finally {
      setLoading(false)
    }
  }

  async function refreshReadingList() {
    if (!user || demo) return
    try {
      setReadingList(await api<ReadingListItem[]>('/reading-list'))
      void refreshRecommendations()
    } catch { /* ignore */ }
  }

  async function refreshAnnouncements() {
    if (demo) return
    try { setAnnouncements(await api<SiteAnnouncement[]>('/announcements/active')) } catch { /* ignore */ }
  }

  async function refreshRecommendations() {
    if (demo) return
    try { setRecommendations(await api<RecommendedManga[]>('/mangas/recommendations?limit=6')) } catch { /* ignore */ }
  }

  async function refreshSavedAccounts() {
    if (demo) return
    try { setSavedAccounts(await api<SavedAccount[]>('/auth/accounts')) } catch { /* ignore */ }
  }

  function dismissAnnouncement(id: number) {
    setDismissedAnnouncementIds((prev) => {
      const next = prev.includes(id) ? prev : [...prev, id]
      try { sessionStorage.setItem('kage95-dismissed-banners', JSON.stringify(next)) } catch { /* ignore */ }
      return next
    })
  }

  async function signedIn(user: User) {
    setShowAccount(false)
    setAccount({ user, favorites: null })
    setSavingAccount(true)
    setError('')
    try {
      const [favorites, rlist] = await Promise.all([
        fetchAccountFavorites(),
        api<ReadingListItem[]>('/reading-list').catch(() => [] as ReadingListItem[]),
      ])
      setAccount({ user, favorites })
      setReadingList(rlist)
      void refreshRecommendations()
      void refreshSavedAccounts()
    } catch (error) {
      setError(errorText(error))
    } finally {
      setSavingAccount(false)
    }
  }

  async function fetchAccountFavorites() {
    if (!guestFavorites.length) return api<number[]>('/favorites')
    let favorites: number[] = []
    for (let offset = 0; offset < guestFavorites.length; offset += 300) {
      favorites = await api<number[]>('/favorites', 'PUT', { ids: guestFavorites.slice(offset, offset + 300) })
    }
    setGuestFavorites([])
    return favorites
  }

  async function reloadFavorites(user: User) {
    setError('')
    setSavingAccount(true)
    try {
      const favorites = await fetchAccountFavorites()
      setAccount((current) => current?.user.id === user.id ? { user, favorites } : current)
    } catch (error) {
      setError(errorText(error))
    } finally {
      setSavingAccount(false)
    }
  }

  function clearSessionState() {
    clearTabToken()
    setAccount(null)
    setReadingList([])
    setShare(null)
    setPage('all')
  }

  async function switchAccount(targetUserId: number) {
    setSavingAccount(true)
    setError('')
    try {
      const { user, token } = await api<{ user: User; token?: string | null }>('/auth/switch', 'POST', { userId: targetUserId })
      if (token) setTabToken(token)
      await signedIn(user)
    } catch (error) {
      setError(errorText(error))
      void refreshSavedAccounts()
    } finally {
      setSavingAccount(false)
    }
  }

  async function logout() {
    setSavingAccount(true)
    setError('')
    try {
      await api('/auth/logout', 'POST')
      clearSessionState()
      void refreshSavedAccounts()
    } catch (error) {
      setError(errorText(error))
    } finally {
      setSavingAccount(false)
    }
  }

  async function toggleFavorite(id: number) {
    const toggleLocal = (current: number[]) => current.includes(id)
      ? current.filter((item) => item !== id)
      : [...current, id]
    if (!user) {
      setGuestFavorites(toggleLocal)
      return
    }
    if (account?.favorites === null || savingFavorite || savingAccount) return
    setSavingFavorite(true)
    setError('')
    const saved = favorites.includes(id)
    try {
      await api(`/favorites/${id}`, saved ? 'DELETE' : 'PUT')
      setAccount((current) => current?.user.id === user.id && current.favorites !== null
        ? { user, favorites: toggleLocal(current.favorites) }
        : current)
    } catch (error) {
      setError(errorText(error))
    } finally {
      setSavingFavorite(false)
    }
  }

  async function saveReadingProgress(mangaId: number) {
    if (!user || savingReading) return
    setSavingReading(true)
    setError('')
    try {
      await api(`/reading-list/${mangaId}`, 'PUT', {
        status: readingDraftStatus,
        currentChapter: Math.max(0, Number(readingDraftChapter) || 0),
      })
      await refreshReadingList()
    } catch (err) {
      setError(errorText(err))
    } finally {
      setSavingReading(false)
    }
  }

  async function removeReadingProgress(mangaId: number) {
    if (!user || savingReading) return
    setSavingReading(true)
    setError('')
    try {
      await api(`/reading-list/${mangaId}`, 'DELETE')
      await refreshReadingList()
    } catch (err) {
      setError(errorText(err))
    } finally {
      setSavingReading(false)
    }
  }

  function toggleGenre(item: string) {
    setSelectedGenres((cur) => cur.includes(item) ? cur.filter((g) => g !== item) : [...cur, item])
  }

  function resetFilters() {
    setQuery('')
    setSelectedGenres([])
    setSortBy('default')
  }

  const visibleMangas = useMemo(() => {
    const filtered = mangas.filter((manga) => {
      const matchesText = [manga.title, manga.japaneseTitle, manga.author, ...manga.genres].join(' ').toLocaleLowerCase('tr-TR')
        .includes(query.trim().toLocaleLowerCase('tr-TR'))
      const matchesGenres = selectedGenres.length === 0 || selectedGenres.every((g) => manga.genres.includes(g))
      return matchesText && matchesGenres && (page !== 'favorites' || favorites.includes(manga.id))
    })
    const copy = [...filtered]
    if (sortBy === 'rating') copy.sort((a, b) => b.rating - a.rating)
    else if (sortBy === 'year') copy.sort((a, b) => b.year - a.year)
    else if (sortBy === 'chapters') copy.sort((a, b) => b.chapters - a.chapters)
    else if (sortBy === 'title') copy.sort((a, b) => a.title.localeCompare(b.title, 'tr-TR'))
    return copy
  }, [mangas, query, selectedGenres, sortBy, page, favorites])

  const filteredReading = readingFilter === 'all'
    ? readingList
    : readingList.filter((item) => item.status === readingFilter)

  function openApplicationShortcut(targetRole: ApplicationRole) {
    if (user) {
      setPreferredAppRole(targetRole)
      setScrollToApps(true)
      setPage('profile')
      return
    }
    setAccountOptions(targetRole === 'author' ? { register: true, applyAsAuthor: true } : { register: true, applyAsAuthor: false })
    setShowAccount(true)
  }

  const favoriteDisabled = checkingSession || savingFavorite || savingAccount || account?.favorites === null
  const showSearch = page === 'all' || page === 'favorites'
  const userBadge = user ? roleLabel(user.role) : ''

  return (
    <div className="site">
      <header className="header">
        <button className="logo" onClick={() => { setPage('all'); resetFilters() }}>
          <span className="logo-kanji">影</span> KAGE<span>95</span>
        </button>
        <nav aria-label="Ana menü">
          <button className={page === 'all' ? 'active' : ''} onClick={() => setPage('all')}>Mangalar</button>
          <button className={page === 'favorites' ? 'active' : ''} onClick={() => setPage('favorites')}>
            Favorilerim ({favorites.length})
          </button>
          {!demo && <button className={page === 'reading' ? 'active' : ''} onClick={() => setPage('reading')}>
            Listem ({readingList.length})
          </button>}
          {!demo && <button className={page === 'collections' ? 'active' : ''} onClick={() => setPage('collections')}>
            <Layers size={14} /> Koleksiyonlar
          </button>}
          {!demo && <button className={page === 'forum' ? 'active' : ''} onClick={() => setPage('forum')}>
            <MessageSquare size={14} /> Forum
          </button>}
          {!demo && <button className={page === 'leaderboard' ? 'active' : ''} onClick={() => setPage('leaderboard')}>
            <Trophy size={14} /> Liderlik
          </button>}
          {!demo && <button className={page === 'community' ? 'active' : ''} onClick={() => {
            setShare(null)
            setPage('community')
          }}>Arkadaşlar</button>}
          {!demo && canManageCatalog(user) && (
            <button className={page === 'admin' ? 'active' : ''} onClick={() => setPage('admin')}>
              <Shield size={14} /> {user?.role === 'admin' ? 'Admin' : user?.role === 'moderator' ? 'Mod' : 'Yazar'}
            </button>
          )}
        </nav>
        {showSearch && <label className="search">
          <Search size={16} />
          <input aria-label="Manga ara" value={query} onChange={(event) => setQuery(event.target.value)} placeholder="Manga, yazar veya tür ara…" />
        </label>}
        {!demo && <div className="account-controls">
          {user ? (
            <>
              <NotificationsBell
                user={user}
                onOpenManga={(id) => { setPage('all'); setSelectedId(id) }}
                onOpenCommunity={() => setPage('community')}
              />
              <button
                className={`user-pill ${page === 'profile' ? 'active' : ''}`}
                onClick={() => setPage('profile')}
                title="Hesabım sayfasına git">
                <span className="user-pill-dot">
                  {user.avatarUrl
                    ? <img src={mediaUrl(user.avatarUrl)} alt={user.username} />
                    : user.username[0]?.toUpperCase()}
                </span>
                <span>@{user.username}</span>
                {userBadge && <span className={`role-badge role-${user.role}`}>{userBadge}</span>}
              </button>
              <AccountSwitcher
                accounts={savedAccounts}
                busy={savingAccount || savingFavorite}
                onSwitch={(id) => void switchAccount(id)}
                onAddAccount={() => {
                  setAccountOptions({ register: false, applyAsAuthor: false })
                  setShowAccount(true)
                }}
                onLogout={() => void logout()}
              />
            </>
          ) : (
            <div className="account-guest-controls">
              {savedAccounts.length > 0 && (
                <AccountSwitcher
                  accounts={savedAccounts}
                  busy={savingAccount || checkingSession}
                  onSwitch={(id) => void switchAccount(id)}
                  onAddAccount={() => {
                    setAccountOptions({ register: false, applyAsAuthor: false })
                    setShowAccount(true)
                  }}
                  onLogout={() => void logout()}
                />
              )}
              <button className="primary" disabled={checkingSession} onClick={() => setShowAccount(true)}>Giriş yap</button>
            </div>
          )}
        </div>}
      </header>

      <main>
        {!demo && announcements
          .filter((a) => !dismissedAnnouncementIds.includes(a.id))
          .slice(0, 1)
          .map((banner) => (
            <div key={banner.id} className={`site-banner banner-${banner.variant}`} role="region" aria-label="Site duyurusu">
              <div className="site-banner-content">
                <Megaphone size={16} />
                <div>
                  <strong>{banner.title}</strong>
                  <span> · {banner.body}</span>
                </div>
              </div>
              <button
                type="button"
                className="site-banner-close"
                onClick={() => dismissAnnouncement(banner.id)}
                aria-label="Duyuruyu kapat">
                <X size={15} />
              </button>
            </div>
          ))}
        {error && <p role="alert" className="error">{error}</p>}
        {account?.favorites === null && !checkingSession && !savingAccount &&
          <button className="secondary" onClick={() => void reloadFavorites(account.user)}>Favorileri yeniden yükle</button>}

        {page === 'collections' ? (
          <Collections
            user={user}
            mangas={mangas}
            signIn={() => setShowAccount(true)}
            onOpenUser={(u) => setViewingUsername(u)}
            onOpenManga={(id) => { setPage('all'); setSelectedId(id) }}
          />
        ) : page === 'forum' ? (
          <Forum
            user={user}
            mangas={mangas}
            signIn={() => setShowAccount(true)}
            onOpenUser={(u) => setViewingUsername(u)}
            onOpenManga={(id) => { setPage('all'); setSelectedId(id) }}
          />
        ) : page === 'leaderboard' ? (
          <Leaderboard user={user} signIn={() => setShowAccount(true)} onOpenUser={(u) => setViewingUsername(u)} />
        ) : page === 'profile' ? (
          user ? (
            <Profile
              user={user}
              onUserUpdated={(updated) => setAccount((cur) => cur ? { ...cur, user: updated } : cur)}
              onLoggedOut={clearSessionState}
              onNavigate={(target) => setPage(target)}
              scrollToApplications={scrollToApps}
              preferredApplicationRole={preferredAppRole}
              onScrolledToApplications={() => setScrollToApps(false)}
            />
          ) : (
            <section className="community-panel stack">
              <h2>Hesabım</h2>
              <p className="muted">Hesap bilgilerini, rozetlerini ve puan geçmişini görmek için giriş yap.</p>
              <button className="primary align-start" onClick={() => setShowAccount(true)}>Giriş yap</button>
            </section>
          )
        ) : page === 'admin' ? (
          user && canManageCatalog(user) ? (
            <Admin
              user={user}
              mangas={mangas}
              onCatalogChanged={refreshCatalog}
              onAnnouncementsChanged={() => void refreshAnnouncements()}
            />
          ) : (
            <section className="community-panel stack">
              <h2>Yetkisiz Erişim</h2>
              <p className="muted">Bu panel sadece yazar, moderatör ve admin hesaplarına açıktır.</p>
            </section>
          )
        ) : page === 'reading' ? (
          user ? (
            <section className="stack">
              <div className="heading">
                <div><p className="label">OKUMA TAKİBİ</p><h2>Okuma Listem</h2></div>
                <div className="filters">
                  <button className={readingFilter === 'all' ? 'selected' : ''} onClick={() => setReadingFilter('all')}>
                    Tümü ({readingList.length})
                  </button>
                  {(['reading', 'completed', 'plan_to_read', 'dropped'] as ReadingStatus[]).map((st) => (
                    <button key={st} className={readingFilter === st ? 'selected' : ''} onClick={() => setReadingFilter(st)}>
                      {readingStatusLabels[st]} ({readingList.filter((i) => i.status === st).length})
                    </button>
                  ))}
                </div>
              </div>
              {filteredReading.length === 0 ? (
                <div className="empty">
                  <h3>Bu listede henüz manga yok</h3>
                  <p>Bir manganın detayını açıp okuma durumunu ve kaldığın bölümü kaydedebilirsin.</p>
                  <button onClick={() => setPage('all')}>Mangaları keşfet</button>
                </div>
              ) : (
                <div className="reading-grid">
                  {filteredReading.map((item) => (
                    <article key={item.mangaId} className="community-panel reading-card">
                      <img src={mediaUrl(item.cover)} alt={item.title} onClick={() => setSelectedId(item.mangaId)} />
                      <div className="stack">
                        <button className="title align-start" onClick={() => setSelectedId(item.mangaId)}>{item.title}</button>
                        <div className="inline-form">
                          <span className="points-pill">{readingStatusLabels[item.status]}</span>
                          <small className="muted">Bölüm {item.currentChapter} / {item.totalChapters}</small>
                        </div>
                        <div className="inline-form">
                          <button className="secondary" onClick={() => setSelectedId(item.mangaId)}>Detay & Bölümler</button>
                          <button className="danger-btn" disabled={savingReading} onClick={() => void removeReadingProgress(item.mangaId)}>Çıkar</button>
                        </div>
                      </div>
                    </article>
                  ))}
                </div>
              )}
            </section>
          ) : (
            <section className="community-panel stack">
              <h2>Okuma Listem</h2>
              <p className="muted">Okuma durumunu ve kaldığın bölümü takip etmek için giriş yap.</p>
              <button className="primary align-start" onClick={() => setShowAccount(true)}>Giriş yap</button>
            </section>
          )
        ) : page === 'community' ? (
          <Community key={user?.id ?? 'guest'} user={user} mangas={mangas} share={share}
            signIn={() => setShowAccount(true)}
            openManga={(id) => { setShare(null); setSelectedId(id) }}
            onOpenUser={(u) => setViewingUsername(u)} />
        ) : (
          <>
            <section className="intro">
              <div className="intro-watermark" aria-hidden="true">影95</div>
              <div className="intro-eyebrow">
                <Sparkles size={13} /> KAGE95 MANGA PLATFORMU
              </div>
              <h1>İyi hikâyeler,<br /><span>yeni dünyalar.</span></h1>
              <p className="intro-line">
                {demo
                  ? 'Katalog önizlemesi · Favoriler bu tarayıcıda saklanır.'
                  : 'Mangaları keşfet, bölümleri oku, rozet ve puan toplayıp liderlik tablosunda yüksel.'}
              </p>
              {!demo && (
                <div className="intro-actions">
                  <button className="primary" onClick={() => setPage('leaderboard')}>
                    <Trophy size={15} /> Liderlik Tablosu
                  </button>
                  <button className="secondary" onClick={() => user ? setPage('reading') : setShowAccount(true)}>
                    <BookOpen size={15} /> {user ? `Okuma Listem (${readingList.length})` : 'Katıl ve Puan Kazan'}
                  </button>
                  <span className="hero-stat-pill">{mangas.length} seri yayında</span>
                </div>
              )}
            </section>

            {page === 'all' && !demo && recommendations.length > 0 && (
              <section className="rec-section" aria-label="Sana Özel Öneriler">
                <div className="friend-row" style={{ marginBottom: 12 }}>
                  <div>
                    <p className="label">{user ? 'SENİN İÇİN SEÇTİKLERİMİZ' : 'ÖNE ÇIKANLAR'}</p>
                    <h2 className="inline-title" style={{ margin: 0, fontSize: 22 }}>
                      <Sparkles size={19} /> Sana Özel Öneriler
                    </h2>
                  </div>
                </div>
                <div className="rec-strip">
                  {recommendations.map(({ manga: rec, reason }) => (
                    <button
                      key={rec.id}
                      type="button"
                      className="rec-card"
                      onClick={() => setSelectedId(rec.id)}>
                      <img src={mediaUrl(rec.cover)} alt={rec.title} />
                      <div className="rec-card-body">
                        <strong>{rec.title}</strong>
                        <small className="rec-reason">{reason}</small>
                        <div className="inline-form">
                          <span className="cover-rating">
                            <Star size={11} fill="currentColor" /> {rec.rating.toLocaleString('tr-TR')}
                          </span>
                          <small className="muted">{rec.uploadedChapters > 0 ? `${rec.uploadedChapters} bölüm` : `${rec.chapters} bölüm`}</small>
                        </div>
                      </div>
                    </button>
                  ))}
                </div>
              </section>
            )}

            <section className="catalog">
              <div className="heading">
                <div><p className="label">KÜTÜPHANE</p><h2>{page === 'all' ? 'Mangalar' : 'Favorilerim'}</h2></div>
                <div className="inline-form">
                  {!loading && !catalogError && <span className="muted">{visibleMangas.length} manga</span>}
                  <label className="sort-box">
                    <ArrowUpDown size={14} />
                    <select aria-label="Sıralama" value={sortBy} onChange={(e) => setSortBy(e.target.value as MangaSort)}>
                      <option value="default">Varsayılan</option>
                      <option value="rating">En Yüksek Puan</option>
                      <option value="year">En Yeni Yıl</option>
                      <option value="chapters">En Çok Bölüm</option>
                      <option value="title">A – Z</option>
                    </select>
                  </label>
                </div>
              </div>

              <div className="filters">
                <button className={selectedGenres.length === 0 ? 'selected' : ''} onClick={() => setSelectedGenres([])}>Tümü</button>
                {genres.map((item) => (
                  <button
                    key={item}
                    className={selectedGenres.includes(item) ? 'selected' : ''}
                    onClick={() => toggleGenre(item)}>
                    {item}
                  </button>
                ))}
              </div>

              {catalogError && <div className="empty">
                <p role="alert">{catalogError}</p>
                <button onClick={() => { setLoading(true); void refreshCatalog() }}>Tekrar dene</button>
              </div>}
              {loading && <p role="status" className="muted">Katalog yükleniyor…</p>}
              {!loading && !catalogError && (visibleMangas.length > 0 ? (
                <div className="manga-list">
                  {visibleMangas.map((manga) => {
                    const isFavorite = favorites.includes(manga.id)
                    const track = readingList.find((r) => r.mangaId === manga.id)
                    return (
                      <article className="card" key={manga.id} style={{ '--card-accent': manga.accent } as React.CSSProperties}>
                        <div className="cover-wrap">
                          <button className="cover" onClick={() => setSelectedId(manga.id)}>
                            <img src={mediaUrl(manga.cover)} alt={`${manga.title} kapağı`} />
                            <div className="cover-scrim">
                              <span className="cover-rating" title={manga.ratingCount ? 'Topluluk puanı' : 'Katalog puanı'}>
                                <Star size={13} fill="currentColor" /> {manga.rating.toLocaleString('tr-TR')}
                              </span>
                              <span className="cover-status">{manga.status}</span>
                            </div>
                          </button>
                          <button className={`favorite glass-fav ${isFavorite ? 'saved' : ''}`}
                            onClick={() => void toggleFavorite(manga.id)} disabled={favoriteDisabled}
                            aria-label={`${manga.title} · ${isFavorite ? 'Favorilerden çıkar' : 'Favoriye ekle'}`}
                            aria-pressed={isFavorite}>
                            <Heart size={16} fill={isFavorite ? 'currentColor' : 'none'} />
                          </button>
                        </div>
                        <div className="card-info">
                          <button className="title" onClick={() => setSelectedId(manga.id)}>{manga.title}</button>
                          {manga.japaneseTitle && manga.japaneseTitle !== manga.title && (
                            <small className="jp-title">{manga.japaneseTitle}</small>
                          )}
                          <p className="card-meta">{manga.author} · {manga.year}</p>
                          <div className="card-genres">
                            {manga.genres.slice(0, 3).map((g) => <span key={g}>{g}</span>)}
                          </div>
                          <div className="card-footer">
                            <small><BookOpen size={12} /> {manga.chapters} bölüm</small>
                            <small><Eye size={12} /> {manga.views}</small>
                            {track && <small className="track-chip">{readingStatusLabels[track.status]} · B.{track.currentChapter}</small>}
                          </div>
                        </div>
                      </article>
                    )
                  })}
                </div>
              ) : (
                <div className="empty">
                  <h3>{page === 'favorites' && !favorites.length ? 'Henüz favorin yok' : 'Manga bulunamadı'}</h3>
                  {page === 'favorites' && !favorites.length
                    ? <button onClick={() => { setPage('all'); resetFilters() }}>Mangaları keşfet</button>
                    : <><p>Arama veya filtre seçimini değiştir.</p><button onClick={resetFilters}>Filtreleri temizle</button></>}
                </div>
              ))}
            </section>
          </>
        )}
      </main>

      {!demo && (
        <footer className="site-footer">
          <div className="site-footer-brand">
            <strong><span className="logo-kanji">影</span> KAGE95</strong>
            <small className="muted">Topluluk odaklı manga kataloğu ve okuyucu platformu</small>
          </div>
          <div className="inline-form">
            <button type="button" className="secondary compact-btn" onClick={() => openApplicationShortcut('author')}>
              Yazar Ol
            </button>
            <button type="button" className="secondary compact-btn" onClick={() => openApplicationShortcut('moderator')}>
              Moderatör Başvurusu
            </button>
          </div>
        </footer>
      )}

      {selected && !showAccount && activeChapterId === null && (
        <Modal label={selected.title} close={() => setSelectedId(null)} className="manga-dialog">
          <div className="manga-detail">
            <img src={mediaUrl(selected.cover)} alt={`${selected.title} kapağı`} />
            <div>
              <p className="label">MANGA DETAYI</p>
              <h2>{selected.title}</h2>
              {selected.japaneseTitle && <small className="jp-title">{selected.japaneseTitle}</small>}
              <p className="author">{selected.author} · {selected.year} · {selected.chapters} bölüm · {selected.views} görüntülenme</p>
              <p>{selected.summary}</p>
              <div className="tags">{selected.genres.map((item) => <span key={item}>{item}</span>)}</div>
              <div className="inline-form">
                <button className="modal-favorite" disabled={favoriteDisabled} onClick={() => void toggleFavorite(selected.id)}>
                  <Heart size={17} fill={favorites.includes(selected.id) ? 'currentColor' : 'none'} />
                  {favorites.includes(selected.id) ? 'Favorilerden çıkar' : 'Favoriye ekle'}
                </button>
                {!demo && <button className="secondary" onClick={() => {
                  if (!user) { setShowAccount(true); return }
                  setShare(selected)
                  setSelectedId(null)
                  setPage('community')
                }}>Arkadaşına gönder</button>}
              </div>
              {error && <p role="alert" className="error">{error}</p>}
            </div>
          </div>

          {!demo && (
            <section className="discussion stack">
              <h3>Okuma Durumu & İlerleme</h3>
              {user ? (
                <div className="inline-form">
                  <select value={readingDraftStatus} onChange={(e) => setReadingDraftStatus(e.target.value as ReadingStatus)}>
                    {(['reading', 'completed', 'plan_to_read', 'dropped'] as ReadingStatus[]).map((st) => (
                      <option key={st} value={st}>{readingStatusLabels[st]}</option>
                    ))}
                  </select>
                  <label className="inline-form">
                    <span className="muted">Bölüm:</span>
                    <input
                      type="number"
                      min={0}
                      max={99999}
                      style={{ width: 82 }}
                      value={readingDraftChapter}
                      onChange={(e) => setReadingDraftChapter(e.target.value)}
                    />
                  </label>
                  <button className="primary" disabled={savingReading} onClick={() => void saveReadingProgress(selected.id)}>
                    {selectedReading ? 'Güncelle' : 'Listeye ekle'}
                  </button>
                  {selectedReading && (
                    <button className="danger-btn" disabled={savingReading} onClick={() => void removeReadingProgress(selected.id)}>
                      Listeden çıkar
                    </button>
                  )}
                </div>
              ) : (
                <button className="secondary align-start" onClick={() => setShowAccount(true)}>Okuma takibi için giriş yap</button>
              )}
            </section>
          )}

          {!demo && (
            <section className="discussion stack">
              <h3 className="inline-title"><BookOpen size={18} /> Bölümler ({selectedChapters.length})</h3>
              {loadingChapters && <p className="muted">Bölümler yükleniyor…</p>}
              {!loadingChapters && selectedChapters.length === 0 && (
                <p className="muted">Henüz yüklenmiş bölüm yok.</p>
              )}
              {!loadingChapters && selectedChapters.length > 0 && (
                <div className="chapters-list">
                  {selectedChapters.map((ch) => (
                    <button
                      key={ch.id}
                      className="chapter-row"
                      onClick={() => setActiveChapterId(ch.id)}>
                      <span><strong>Bölüm {ch.chapterNumber}</strong> · {ch.title}</span>
                      <small className="muted">{ch.pageCount} sayfa → Oku</small>
                    </button>
                  ))}
                </div>
              )}
            </section>
          )}

          {!demo && <Discussion key={`${selected.id}-${user?.id ?? 'guest'}`} mangaId={selected.id} user={user}
            signIn={() => setShowAccount(true)}
            ratingChanged={() => void refreshCatalog()}
            onOpenUser={(u) => { setSelectedId(null); setViewingUsername(u) }} />}
        </Modal>
      )}

      {activeChapterId !== null && (
        <Reader
          chapterId={activeChapterId}
          user={user}
          onSelectChapter={(id) => setActiveChapterId(id)}
          onCompleted={() => void refreshReadingList()}
          onOpenUser={(u) => setViewingUsername(u)}
          onClose={() => setActiveChapterId(null)}
        />
      )}

      {viewingUsername && (
        <PublicProfileModal
          username={viewingUsername}
          currentUser={user}
          onClose={() => setViewingUsername(null)}
        />
      )}

      {showAccount && (
        <Account
          close={() => { setShowAccount(false); setAccountOptions({}) }}
          signedIn={signedIn}
          initialRegister={accountOptions.register}
          initialApplyAsAuthor={accountOptions.applyAsAuthor}
        />
      )}

      {toastPoints !== null && (
        <div className="points-toast" role="status" aria-live="polite">
          ✨ <strong>+{toastPoints}</strong> puan kazandın!
        </div>
      )}
    </div>
  )
}

export default App
