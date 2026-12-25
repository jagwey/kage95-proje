export type UserRole = 'user' | 'author' | 'moderator' | 'admin'
export type ApplicationRole = 'author' | 'moderator'
export type ApplicationStatus = 'pending' | 'approved' | 'rejected'

export type RoleApplication = {
  id: number
  userId: number
  username: string
  fullName: string
  currentRole: UserRole
  requestedRole: ApplicationRole
  message: string
  portfolioUrl: string | null
  status: ApplicationStatus
  reviewedByUsername: string | null
  reviewNote: string | null
  createdAt: string
  reviewedAt: string | null
}
export type ReadingStatus = 'reading' | 'completed' | 'plan_to_read' | 'dropped'
export type MangaSort = 'default' | 'rating' | 'year' | 'chapters' | 'title'

export type User = {
  id: number
  username: string
  firstName: string
  lastName: string
  email: string
  role: UserRole
  bio?: string | null
  avatarUrl?: string | null
  mutedUntil?: string | null
}

export type SavedAccount = {
  id: number
  username: string
  firstName: string
  lastName: string
  role: UserRole
  avatarUrl?: string | null
  active: boolean
}

export type ProfileSummary = { id: number; username: string; role: UserRole }
export type Friend = ProfileSummary & { status: 'pending' | 'accepted'; requestedBy: number }
export type BlockedUser = ProfileSummary

export type Badge = {
  code: string
  name: string
  description: string
  icon: string
  unlocked: boolean
  unlockedAt: string | null
}

export type NotificationItem = {
  id: number
  type: string
  title: string
  body: string
  linkMangaId: number | null
  isRead: boolean
  createdAt: string
}

export type NotificationsResponse = {
  unreadCount: number
  items: NotificationItem[]
}

export type Comment = {
  id: number
  userId: number
  username: string
  role: UserRole
  body: string
  createdAt: string
  parentId: number | null
  chapterId: number | null
  likeCount: number
  likedByMe: boolean
}

export type Discussion = {
  rating: { average: number | null; count: number; mine: number | null }
  comments: Comment[]
  hasMore: boolean
}

export type LikeToggleResult = { liked: boolean; likeCount: number }

export type Message = {
  id: number
  senderId: number
  body: string | null
  mangaId: number | null
  mangaTitle: string | null
  createdAt: string
}
export type History = { messages: Message[]; hasMore: boolean }

export type ReadingListItem = {
  mangaId: number
  title: string
  cover: string
  totalChapters: number
  status: ReadingStatus
  currentChapter: number
  updatedAt: string
}

export type ChapterSummary = {
  id: number
  mangaId: number
  chapterNumber: number
  title: string
  pageCount: number
  createdAt: string
}

export type ChapterPage = { id: number; pageNumber: number; imageUrl: string }

export type ChapterDetail = {
  id: number
  mangaId: number
  mangaTitle: string
  chapterNumber: number
  title: string
  createdAt: string
  pages: ChapterPage[]
  previousChapterId: number | null
  nextChapterId: number | null
}

export type LeaderboardRow = {
  rank: number
  userId: number
  username: string
  role: UserRole
  avatarUrl: string | null
  points: number
  level: number
  title: string
}

export type LeaderboardMe = {
  rank: number | null
  points: number
  totalPoints: number
  level: number
  title: string
  levelRequired: number
  nextLevelRemaining: number
  nextTitle: string | null
  nextTitleRemaining: number
}

export type PointRule = { action: string; name: string; points: number; rule: string }

export type LeaderboardResponse = {
  period: 'tum' | 'ay' | 'hafta'
  updatedAt: string
  list: LeaderboardRow[]
  me: LeaderboardMe | null
  rules: PointRule[]
  dailyCap: number
}

export type PointHistoryItem = {
  id: number
  action: string
  label: string
  points: number
  note: string | null
  createdAt: string
}

export type ProfileStats = {
  favoritesCount: number
  readingCount: number
  completedCount: number
  ratingsCount: number
  commentsCount: number
  friendsCount: number
}

export type MyProfile = {
  id: number
  username: string
  firstName: string
  lastName: string
  email: string
  role: UserRole
  bio: string | null
  avatarUrl: string | null
  createdAt: string
  rank: LeaderboardMe
  stats: ProfileStats
  badges: Badge[]
  recentPoints: PointHistoryItem[]
}

export type PublicProfile = {
  id: number
  username: string
  role: UserRole
  bio: string | null
  avatarUrl: string | null
  createdAt: string
  rank: number | null
  totalPoints: number
  level: number
  title: string
  stats: ProfileStats
  badges: Badge[]
}

export type AdminStats = {
  users: number
  mangas: number
  chapters: number
  comments: number
  ratings: number
  messages: number
}

export type AdminUser = {
  id: number
  username: string
  firstName: string
  lastName: string
  email: string
  role: UserRole
  totalPoints: number
  level: number
  title: string
  bannedUntil: string | null
  banReason: string | null
  mutedUntil: string | null
  createdAt: string
}

export type AuditLog = {
  id: number
  actorUsername: string
  action: string
  target: string
  details: string | null
  createdAt: string
}

export type ForumCategory = {
  key: string
  name: string
  kanji: string
  description: string
  staffOnly: boolean
  topicCount: number
}

export type ForumAuthor = {
  id: number
  username: string
  role: UserRole
  avatarUrl: string | null
  level: number
  title: string
}

export type ForumTopicSummary = {
  id: number
  category: string
  title: string
  excerpt: string
  mangaId: number | null
  mangaTitle: string | null
  mangaCover: string | null
  chapterNumber: number | null
  isSpoiler: boolean
  spoilerAutoUnlocked: boolean
  isPinned: boolean
  isLocked: boolean
  viewCount: number
  acceptedReplyId: number | null
  replyCount: number
  likeCount: number
  likedByMe: boolean
  createdAt: string
  lastActivityAt: string
  updatedAt: string | null
  author: ForumAuthor
}

export type ForumReply = {
  id: number
  topicId: number
  body: string
  isSpoiler: boolean
  likeCount: number
  likedByMe: boolean
  createdAt: string
  updatedAt: string | null
  author: ForumAuthor
}

export type ForumTopicDetail = Omit<ForumTopicSummary, 'excerpt'> & {
  body: string
  replies: ForumReply[]
}

export type ForumListResponse = {
  categories: ForumCategory[]
  topics: ForumTopicSummary[]
  hasMore: boolean
}

export type SiteAnnouncement = {
  id: number
  title: string
  body: string
  variant: 'info' | 'warning' | 'promo'
  isActive: boolean
  createdAt: string
}

export type CollectionOwner = {
  id: number
  username: string
  role: UserRole
  avatarUrl: string | null
  level: number
  title: string
}

export type CollectionItem = {
  mangaId: number
  mangaTitle: string
  mangaCover: string
  rating: number
  chapters: number
  note: string
  addedAt: string
}

export type UserCollection = {
  id: number
  title: string
  description: string
  isPublic: boolean
  createdAt: string
  updatedAt: string
  owner: CollectionOwner
  items: CollectionItem[]
}

export type RecommendedManga = {
  manga: {
    id: number
    title: string
    japaneseTitle: string
    author: string
    genres: string[]
    summary: string
    cover: string
    status: string
    rating: number
    ratingCount: number
    chapters: number
    uploadedChapters: number
    year: number
    views: string
    accent: string
  }
  reason: string
}

export type ActionResult = { pointsEarned?: number }

export class ApiError extends Error {
  constructor(public status: number, message: string) { super(message) }
}

type PointsListener = (points: number) => void
const pointsListeners = new Set<PointsListener>()

export function subscribePoints(listener: PointsListener) {
  pointsListeners.add(listener)
  return () => { pointsListeners.delete(listener) }
}

export function notifyPoints(points?: number) {
  if (typeof points === 'number' && points > 0) {
    pointsListeners.forEach((fn) => fn(points))
  }
}

const tabTokenKey = 'kage95_tab_token'

export function getTabToken(): string | null {
  try {
    return sessionStorage.getItem(tabTokenKey)
  } catch {
    return null
  }
}

export function setTabToken(token?: string | null) {
  try {
    if (token) sessionStorage.setItem(tabTokenKey, token)
    else sessionStorage.removeItem(tabTokenKey)
  } catch {
    /* ignore storage errors */
  }
}

export function clearTabToken() {
  setTabToken(null)
}

export async function api<T = void>(path: string, method = 'GET', body?: object): Promise<T> {
  let response: Response
  const tabToken = getTabToken()
  try {
    response = await fetch('/api' + path, {
      method,
      headers: {
        ...(tabToken ? { Authorization: `Bearer ${tabToken}` } : {}),
        ...(method === 'GET' ? {} : { 'X-Kage95': '1' }),
        ...(body ? { 'Content-Type': 'application/json' } : {}),
      },
      body: body ? JSON.stringify(body) : undefined,
    })
  } catch {
    throw new ApiError(0, 'Sunucuya bağlanılamadı. Bağlantını kontrol edip tekrar dene.')
  }
  const json = response.headers.get('content-type')?.includes('application/json')
  if (!response.ok) {
    const payload = json ? await response.json() : null
    throw new ApiError(response.status, payload?.error || 'Sunucu işlemi tamamlayamadı.')
  }
  if (response.status === 204 || (response.status === 201 && !json)) return undefined as T
  if (!json) throw new ApiError(0, 'Sunucu beklenen yanıtı vermedi.')
  const data = await response.json()
  if (data && typeof data === 'object' && 'pointsEarned' in data) {
    notifyPoints((data as ActionResult).pointsEarned)
  }
  return data as T
}

export async function uploadImage(path: string, file: File): Promise<string> {
  const form = new FormData()
  form.append('file', file)
  const tabToken = getTabToken()
  let response: Response
  try {
    response = await fetch('/api' + path, {
      method: 'POST',
      headers: {
        ...(tabToken ? { Authorization: `Bearer ${tabToken}` } : {}),
        'X-Kage95': '1',
      },
      body: form,
    })
  } catch {
    throw new ApiError(0, 'Görsel yüklenemedi. Bağlantını kontrol et.')
  }
  const json = response.headers.get('content-type')?.includes('application/json')
  if (!response.ok) {
    const payload = json ? await response.json() : null
    throw new ApiError(response.status, payload?.error || 'Görsel yüklenemedi.')
  }
  const data = (await response.json()) as { url: string }
  return data.url
}

export function mediaUrl(path: string | null | undefined): string {
  if (!path) return ''
  if (/^(https?:)?\/\//.test(path) || path.startsWith('/')) return path
  return `${import.meta.env.BASE_URL}${path}`
}

export function roleLabel(role: UserRole): string {
  if (role === 'admin') return 'ADMIN'
  if (role === 'moderator') return 'MOD'
  if (role === 'author') return 'YAZAR'
  return ''
}

export function isStaff(user: User | null): boolean {
  return user?.role === 'admin' || user?.role === 'moderator'
}

export function canManageCatalog(user: User | null): boolean {
  return user?.role === 'admin' || user?.role === 'moderator' || user?.role === 'author'
}

export const readingStatusLabels: Record<ReadingStatus, string> = {
  reading: 'Okuyorum',
  completed: 'Tamamladım',
  plan_to_read: 'Planlıyorum',
  dropped: 'Bıraktım',
}

export function errorText(error: unknown) {
  return error instanceof Error ? error.message : 'Bir hata oluştu.'
}

const dateFormat = new Intl.DateTimeFormat('tr-TR', { dateStyle: 'short', timeStyle: 'short' })
export const formatDate = (value: string) => dateFormat.format(new Date(value))
