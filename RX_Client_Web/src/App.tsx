import React from 'react';
import { AmbientGlow } from './components/AmbientGlow';
import { PlayerBar } from './components/PlayerBar';
import { Sidebar } from './components/Sidebar';
import { ToastContainer } from './components/ToastContainer';
import { TopBar } from './components/TopBar';
import { AppProvider, useApp } from './context/AppContext';
import { ArtistStudioPage } from './pages/ArtistStudioPage';
import { AuthPage } from './pages/AuthPage';
import { HomePage } from './pages/HomePage';
import { LibraryPage } from './pages/LibraryPage';
import { MashupPage } from './pages/MashupPage';
import { NowPlayingPage } from './pages/NowPlayingPage';
import { PlaylistDetailPage } from './pages/PlaylistDetailPage';
import { ProfilePage } from './pages/ProfilePage';
import { SearchPage } from './pages/SearchPage';
import { SettingsPage } from './pages/SettingsPage';

const AppContent: React.FC = () => {
  const { loadingAuth, token, profile, page, currentSong, ambientGlowEnabled } = useApp();

  if (loadingAuth) {
    return (
      <div className="flex h-full items-center justify-center bg-[#09090B] text-sm text-zinc-400">
        Đang khởi động Cadenza...
      </div>
    );
  }

  if (!token || !profile) {
    return (
      <>
        <AuthPage />
        <ToastContainer />
      </>
    );
  }

  const renderPage = () => {
    switch (page) {
      case 'search':
        return <SearchPage />;
      case 'library':
        return <LibraryPage />;
      case 'playlist':
        return <PlaylistDetailPage />;
      case 'now-playing':
        return <NowPlayingPage />;
      case 'mashup':
        return <MashupPage />;
      case 'artist-studio':
        return <ArtistStudioPage />;
      case 'profile':
        return <ProfilePage />;
      case 'settings':
        return <SettingsPage />;
      default:
        return <HomePage />;
    }
  };

  return (
    <div className="relative flex h-full w-full flex-col overflow-hidden bg-[#09090B] text-zinc-100">
      {ambientGlowEnabled && currentSong?.thumbnailUrl && (
        <AmbientGlow imageUrl={currentSong.thumbnailUrl} />
      )}

      <div className="z-10 flex min-h-0 flex-1 overflow-hidden">
        <Sidebar />
        <div className="flex min-w-0 flex-1 flex-col overflow-hidden">
          <TopBar />
          <main className="flex-1 overflow-y-auto px-5 py-6 sm:px-8">{renderPage()}</main>
        </div>
      </div>

      <PlayerBar />
      <ToastContainer />
    </div>
  );
};

export function App() {
  return (
    <AppProvider>
      <AppContent />
    </AppProvider>
  );
}

export default App;
