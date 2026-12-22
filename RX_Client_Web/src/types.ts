export enum UserRole {
  Listener = 0,
  Producer = 1,
  Composer = 2,
  Singer = 3,
  Admin = 99,
}

export interface LoginResponse {
  token: string;
  userId: number;
  username: string;
  role: UserRole;
  planName: string;
  planId: number;
  subscriptionExpireDate?: string | null;
}

export interface SongDto {
  id: number;
  title: string;
  artistName: string;
  albumName: string;
  albumId?: number | null;
  genreId: number;
  genreName: string;
  duration: number;
  thumbnailUrl: string;
  isExclusive: boolean;
  isLocked: boolean;
  listenCount: number;
  uploadedById: number;
  uploadedDate: string;
  instrumentalUrl?: string | null;
  vocalUrl?: string | null;
  lyrics?: string | null;
  hasStems: boolean;
}

export interface PlaylistDto {
  id: number;
  name: string;
  isPublic: boolean;
  createdDate: string;
  songCount: number;
  coverUrl?: string | null;
}

export interface PlaylistDetailDto extends PlaylistDto {
  songs: SongDto[];
}

export interface GenreDto {
  id: number;
  name: string;
  description: string;
  songCount: number;
}

export interface AlbumDto {
  id: number;
  title: string;
  artistId: number;
  artistName: string;
  releaseDate: string;
  coverImageUrl: string;
  songCount: number;
  songs: SongDto[];
}

export interface SubscriptionPlanDto {
  id: number;
  name: string;
  price: number;
  maxBitrate: number;
  allowExclusiveContent: boolean;
  description: string;
}

export interface UserProfileDto {
  id: number;
  username: string;
  email?: string | null;
  profileImageUrl?: string | null;
  role: UserRole;
  planId: number;
  planName: string;
  maxBitrate: number;
  subscriptionExpireDate?: string | null;
  isArtist: boolean;
  bio: string;
  followersCount: number;
  isVerified: boolean;
  totalListens: number;
  uploadedSongs: SongDto[];
  albums: AlbumDto[];
}

export interface ApiMessageResponse {
  message: string;
  id?: number | null;
  url?: string | null;
  expireDate?: string | null;
  transactionId?: number | null;
}

export type AppPage =
  | 'home'
  | 'search'
  | 'library'
  | 'playlist'
  | 'now-playing'
  | 'mashup'
  | 'artist-studio'
  | 'profile'
  | 'settings';
