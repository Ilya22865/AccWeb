export type UserRole = 'User' | 'Admin'
export type DriverRank = 'Rookie' | 'Iron' | 'Bronze' | 'Silver' | 'Gold'
export type TeamRole = 'Owner' | 'Participant'
export type TeamInvitationStatus =
  | 'Invited'
  | 'Rejected'
  | 'Accepted'
  | 'Cancelled'
  | 'Expired'
export type RaceStatus =
  | 'Scheduled'
  | 'InProgress'
  | 'Finished'
  | 'Cancelled'
  | 'RegistrationClosed'
export type NotificationType =
  | 'InvitationReceived'
  | 'InvitationAccepted'
  | 'InvitationRejected'
  | 'EntryConfirmed'
  | 'RaceFinished'
  | 'RaceCancelled'

export interface PagedResponse<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

export interface LoginResponse {
  token: string
  refreshToken: string
  userId: number
  nickName: string
  avatarUrl: string | null
  role: UserRole
}

export interface RefreshTokenResponse {
  accessToken: string
  refreshToken: string
}

export interface ProfileResponse {
  id: number
  fullName: string | null
  nickName: string
  country: string | null
  avatarUrl: string | null
  rating: number
  rank: DriverRank
  racesCount: number
  winsCount: number
  topTenCount: number
  podiumsCount: number
}

export interface RatingResponse {
  rating: number
  rank: DriverRank
  racesCount: number
  winsCount: number
  topTenCount: number
  podiumsCount: number
}

export interface RatingHistoryResponse {
  id: number
  raceId: number
  position: number
  oldRating: number
  newRating: number
  ratingDelta: number
  createdAt: string
}

export interface UpdateProfileRequest {
  fullName: string
  country: string | null
}

export interface TeamResponse {
  id: number
  name: string
  tag: string
  avatarUrl: string | null
  racesCount: number
  averageRating: number
  ownerId: number
}

export interface TeamMemberResponse {
  id: number
  teamId: number
  driverId: number
  nickName: string
  fullName: string | null
  country: string | null
  avatarUrl: string | null
  rating: number
  role: TeamRole
  joinedAt: string
  leftAt: string | null
}

export interface MyInvitationResponse {
  id: number
  teamId: number
  teamName: string
  teamTag: string
  teamAvatarUrl: string | null
  invitedByDriverId: number
  invitedByNickName: string
  createdAt: string
  expiresAt: string | null
}

export interface SentInvitationResponse {
  id: number
  invitedDriverId: number
  invitedNickName: string
  status: TeamInvitationStatus
  createdAt: string
  expiresAt: string | null
  respondedAt: string | null
}

export interface TeamEntryDriverResponse {
  driverId: number
  authUserId: number
  nickName: string
  fullName: string | null
  country: string | null
  avatarUrl: string | null
  rating: number
}

export interface TeamEntryResponse {
  id: number
  teamId: number
  teamName: string
  teamTag: string
  raceId: number
  slot: number
  name: string
  carNumber: string | null
  drivers: TeamEntryDriverResponse[]
}

export interface CreateTeamEntryRequest {
  raceId: number
  slot?: number | null
  name?: string | null
  carNumber?: string | null
  driverIds: number[]
}

export interface UpdateTeamEntryRequest {
  name?: string | null
  carNumber?: string | null
  driverIds?: number[] | null
}

export interface CreateTeamRequest {
  name: string
  tag: string
}

export interface UpdateTeamRequest {
  name?: string | null
  tag?: string | null
  avatarUrl?: string | null
}

export interface RaceResponse {
  id: number
  name: string
  track: string
  startsAt: string
  laps: number
  description: string | null
  status: RaceStatus
  createdByAuthUserId: number
  createdAt: string
}

export interface RaceResultResponse {
  authUserId: number
  teamId: number
  position: number
  bestLapMs: number | null
}

export interface CreateRaceRequest {
  name: string
  track?: string | null
  startsAt: string
  laps: number
  description?: string | null
}

export interface UpdateRaceRequest {
  name?: string | null
  track?: string | null
  startsAt?: string | null
  laps?: number | null
  description?: string | null
}

export interface FinishRaceItem {
  authUserId: number
  teamId: number
  position: number
  bestLapMs?: number | null
}

export interface FinishRaceRequest {
  results: FinishRaceItem[]
}

export interface NotificationResponse {
  id: number
  type: NotificationType
  title: string
  body: string | null
  teamId: number | null
  raceId: number | null
  isRead: boolean
  createdAt: string
}
