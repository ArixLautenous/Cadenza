import React, { useCallback, useEffect, useState } from 'react';
import { Crown, Headphones, KeyRound, Mail, RefreshCw, Sparkles, UserCheck } from 'lucide-react';
import { api } from '../api/client';
import { useApp } from '../context/AppContext';
import { UserRole } from '../types';

type AuthMode = 'login' | 'register' | 'forgot' | 'reset';

export const AuthPage: React.FC = () => {
  const { loginSuccess, notify } = useApp();
  const [mode, setMode] = useState<AuthMode>('login');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [info, setInfo] = useState('');
  const [connState, setConnState] = useState<{
    checking: boolean;
    ok: boolean;
    label: string;
  }>({ checking: true, ok: false, label: 'Đang kiểm tra kết nối RX Server...' });

  const verifyServer = useCallback(async () => {
    setConnState({ checking: true, ok: false, label: 'Đang kiểm tra kết nối RX Server...' });
    const res = await api.checkHealth();
    if (res.ok && res.data) {
      setConnState({
        checking: false,
        ok: true,
        label: `Đã kết nối RX Server • ${res.data.database} • ${res.data.songs} bài hát`,
      });
    } else {
      setConnState({
        checking: false,
        ok: false,
        label: 'Chưa kết nối được RX Server (cổng 5158)',
      });
    }
  }, []);

  useEffect(() => {
    void verifyServer();
  }, [verifyServer]);

  // Form states
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [email, setEmail] = useState('');
  const [role, setRole] = useState<UserRole>(UserRole.Listener);
  const [resetCode, setResetCode] = useState('');

  const handleDemoFill = (u: string) => {
    setMode('login');
    setUsername(u);
    setPassword('12345678');
    setError('');
  };

  const handleLogin = async (e: React.FormEvent) => {
    e.preventDefault();
    setError('');
    setBusy(true);
    try {
      const res = await api.login(username.trim(), password);
      await loginSuccess(res.token);
      notify(`Chào mừng trở lại, ${res.username}!`, 'success');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Đăng nhập thất bại.');
    } finally {
      setBusy(false);
    }
  };

  const handleRegister = async (e: React.FormEvent) => {
    e.preventDefault();
    setError('');
    setBusy(true);
    try {
      await api.register({
        username: username.trim(),
        password,
        confirmPassword,
        email: email.trim(),
        role,
      });
      notify('Đăng ký thành công! Bạn có thể đăng nhập ngay.', 'success');
      setInfo('Đăng ký tài khoản thành công. Hãy đăng nhập bằng thông tin vừa tạo.');
      setMode('login');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Đăng ký thất bại.');
    } finally {
      setBusy(false);
    }
  };

  const handleForgot = async (e: React.FormEvent) => {
    e.preventDefault();
    setError('');
    setInfo('');
    setBusy(true);
    try {
      const res = await api.forgotPassword(email.trim());
      setInfo(res.message || 'Mã xác nhận đã được gửi vào email.');
      setMode('reset');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Không thể gửi mã xác nhận.');
    } finally {
      setBusy(false);
    }
  };

  const handleReset = async (e: React.FormEvent) => {
    e.preventDefault();
    setError('');
    setBusy(true);
    try {
      const res = await api.resetPassword({
        email: email.trim(),
        code: resetCode.trim(),
        newPassword: password,
      });
      setInfo(res.message || 'Đổi mật khẩu thành công!');
      setMode('login');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Đặt lại mật khẩu thất bại.');
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="relative flex h-full w-full items-center justify-center overflow-y-auto bg-[#09090B] p-6">
      <div className="glass relative z-10 grid w-full max-w-4xl grid-cols-1 overflow-hidden rounded-3xl shadow-2xl md:grid-cols-5">
        {/* Left Hero Brand Column */}
        <div className="flex flex-col justify-between border-b border-amber-500/20 bg-[#121218] p-8 md:col-span-2 md:border-b-0 md:border-r">
          <div>
            <div className="flex items-center gap-3">
              <div className="flex h-11 w-11 items-center justify-center rounded-2xl bg-amber-500">
                <Headphones className="h-6 w-6 text-zinc-950" strokeWidth={2.5} />
              </div>
              <div>
                <h1 className="font-[var(--font-display)] text-2xl font-bold text-white">Cadenza</h1>
                <p className="text-[10px] font-semibold uppercase tracking-[0.22em] text-amber-300">
                  Audiophile Edition
                </p>
              </div>
            </div>

            <h2 className="mt-10 font-[var(--font-display)] text-3xl font-semibold leading-tight text-white">
              Âm thanh Lossless &amp; Phòng thu Stem AI ngay trên trình duyệt.
            </h2>
            <p className="mt-4 text-sm leading-relaxed text-zinc-300">
              Trải nghiệm nhạc độ phân giải cao, tách Beat / Vocal Karaoke thời gian thực, phối Mashup 2 bàn xoay và bộ Equalizer 10 băng tần.
            </p>
          </div>

          <div className="mt-8 space-y-2.5 border-t border-white/10 pt-5">
            <p className="text-[11px] font-semibold uppercase tracking-wider text-amber-300/90">
              Đăng nhập nhanh tài khoản mẫu (MK: 12345678)
            </p>
            <div className="flex flex-col gap-2">
              <button
                type="button"
                onClick={() => handleDemoFill('artist')}
                className="flex items-center justify-between rounded-xl border border-amber-400/30 bg-amber-500/10 px-3 py-2 text-left text-xs text-amber-100 transition hover:bg-amber-500/20"
              >
                <span className="flex items-center gap-2 font-medium">
                  <Crown className="h-3.5 w-3.5 text-amber-400" />
                  artist • Producer
                </span>
                <span className="rounded bg-amber-500/25 px-1.5 py-0.5 text-[10px] font-bold text-amber-200">
                  Audiophile
                </span>
              </button>
              <button
                type="button"
                onClick={() => handleDemoFill('pro')}
                className="flex items-center justify-between rounded-xl border border-emerald-400/25 bg-emerald-500/10 px-3 py-2 text-left text-xs text-emerald-100 transition hover:bg-emerald-500/20"
              >
                <span className="flex items-center gap-2 font-medium">
                  <Sparkles className="h-3.5 w-3.5 text-emerald-400" />
                  pro • Người nghe
                </span>
                <span className="rounded bg-emerald-500/25 px-1.5 py-0.5 text-[10px] font-bold text-emerald-200">
                  Like a Pro
                </span>
              </button>
              <button
                type="button"
                onClick={() => handleDemoFill('listener')}
                className="flex items-center justify-between rounded-xl border border-white/10 bg-white/5 px-3 py-2 text-left text-xs text-zinc-200 transition hover:bg-white/10"
              >
                <span className="flex items-center gap-2 font-medium">
                  <UserCheck className="h-3.5 w-3.5 text-zinc-400" />
                  listener • Cơ bản
                </span>
                <span className="rounded bg-zinc-700/60 px-1.5 py-0.5 text-[10px] font-bold text-zinc-300">
                  Standard
                </span>
              </button>
            </div>
          </div>
        </div>

        {/* Right Form Column */}
        <div className="p-8 md:col-span-3">
          {/* Live Connection Status Pill */}
          <div
            className={`mb-4 flex items-center justify-between gap-2 rounded-xl border px-3 py-2 text-[11px] font-medium ${
              connState.checking
                ? 'border-white/10 bg-white/[0.04] text-zinc-300'
                : connState.ok
                ? 'border-emerald-400/30 bg-emerald-500/10 text-emerald-200'
                : 'border-rose-400/35 bg-rose-500/10 text-rose-200'
            }`}
          >
            <span className="flex min-w-0 items-center gap-2">
              <span
                className={`h-2 w-2 shrink-0 rounded-full ${
                  connState.checking
                    ? 'animate-pulse bg-amber-400'
                    : connState.ok
                    ? 'bg-emerald-400 shadow-[0_0_8px_rgba(52,211,153,0.8)]'
                    : 'bg-rose-400'
                }`}
              />
              <span className="truncate">{connState.label}</span>
            </span>
            {!connState.checking && (
              <button
                type="button"
                onClick={() => void verifyServer()}
                className="inline-flex shrink-0 items-center gap-1 rounded-md border border-white/10 bg-white/5 px-2 py-0.5 text-[10px] font-semibold text-zinc-100 transition hover:bg-white/15"
              >
                <RefreshCw className="h-3 w-3" />
                Thử lại
              </button>
            )}
          </div>

          {/* Tabs */}
          <div className="mb-6 flex gap-2 rounded-xl bg-white/[0.04] p-1">
            <button
              type="button"
              onClick={() => { setMode('login'); setError(''); }}
              className={`flex-1 rounded-lg py-2 text-xs font-semibold transition ${
                mode === 'login' ? 'bg-amber-500 text-zinc-950' : 'text-zinc-400 hover:text-white'
              }`}
            >
              Đăng nhập
            </button>
            <button
              type="button"
              onClick={() => { setMode('register'); setError(''); }}
              className={`flex-1 rounded-lg py-2 text-xs font-semibold transition ${
                mode === 'register' ? 'bg-amber-500 text-zinc-950' : 'text-zinc-400 hover:text-white'
              }`}
            >
              Đăng ký
            </button>
            <button
              type="button"
              onClick={() => { setMode('forgot'); setError(''); }}
              className={`flex-1 rounded-lg py-2 text-xs font-semibold transition ${
                mode === 'forgot' || mode === 'reset' ? 'bg-amber-500 text-zinc-950' : 'text-zinc-400 hover:text-white'
              }`}
            >
              Quên MK
            </button>
          </div>

          {error && (
            <div className="mb-4 rounded-xl border border-rose-500/35 bg-rose-500/10 px-3.5 py-2.5 text-xs text-rose-200">
              {error}
            </div>
          )}
          {info && (
            <div className="mb-4 rounded-xl border border-emerald-500/35 bg-emerald-500/10 px-3.5 py-2.5 text-xs text-emerald-200">
              {info}
            </div>
          )}

          {mode === 'login' && (
            <form onSubmit={handleLogin} className="space-y-4">
              <div>
                <label className="mb-1.5 block text-xs font-medium text-zinc-300">Tên tài khoản</label>
                <input
                  required
                  value={username}
                  onChange={(e) => setUsername(e.target.value)}
                  placeholder="Ví dụ: artist"
                  className="w-full rounded-xl border border-white/10 bg-white/[0.05] px-4 py-2.5 text-sm text-white outline-none focus:border-amber-500/60"
                />
              </div>
              <div>
                <label className="mb-1.5 block text-xs font-medium text-zinc-300">Mật khẩu</label>
                <input
                  required
                  type="password"
                  value={password}
                  onChange={(e) => setPassword(e.target.value)}
                  placeholder="••••••••"
                  className="w-full rounded-xl border border-white/10 bg-white/[0.05] px-4 py-2.5 text-sm text-white outline-none focus:border-amber-500/60"
                />
              </div>
              <button
                disabled={busy}
                className="w-full rounded-xl bg-amber-500 py-3 text-sm font-bold text-zinc-950 transition hover:bg-amber-400 disabled:opacity-60"
              >
                {busy ? 'Đang đăng nhập...' : 'Đăng nhập vào Cadenza'}
              </button>
            </form>
          )}

          {mode === 'register' && (
            <form onSubmit={handleRegister} className="space-y-3.5">
              <div>
                <label className="mb-1 block text-xs font-medium text-zinc-300">Tên tài khoản</label>
                <input
                  required
                  minLength={3}
                  value={username}
                  onChange={(e) => setUsername(e.target.value)}
                  placeholder="Tối thiểu 3 ký tự"
                  className="w-full rounded-xl border border-white/10 bg-white/[0.05] px-4 py-2 text-sm text-white outline-none focus:border-amber-500/60"
                />
              </div>
              <div>
                <label className="mb-1 block text-xs font-medium text-zinc-300">Email</label>
                <input
                  required
                  type="email"
                  value={email}
                  onChange={(e) => setEmail(e.target.value)}
                  placeholder="you@example.com"
                  className="w-full rounded-xl border border-white/10 bg-white/[0.05] px-4 py-2 text-sm text-white outline-none focus:border-amber-500/60"
                />
              </div>
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="mb-1 block text-xs font-medium text-zinc-300">Mật khẩu</label>
                  <input
                    required
                    minLength={8}
                    type="password"
                    value={password}
                    onChange={(e) => setPassword(e.target.value)}
                    placeholder="≥ 8 ký tự"
                    className="w-full rounded-xl border border-white/10 bg-white/[0.05] px-4 py-2 text-sm text-white outline-none focus:border-amber-500/60"
                  />
                </div>
                <div>
                  <label className="mb-1 block text-xs font-medium text-zinc-300">Xác nhận</label>
                  <input
                    required
                    type="password"
                    value={confirmPassword}
                    onChange={(e) => setConfirmPassword(e.target.value)}
                    placeholder="Nhập lại MK"
                    className="w-full rounded-xl border border-white/10 bg-white/[0.05] px-4 py-2 text-sm text-white outline-none focus:border-amber-500/60"
                  />
                </div>
              </div>
              <div>
                <label className="mb-1 block text-xs font-medium text-zinc-300">Vai trò của bạn</label>
                <select
                  value={role}
                  onChange={(e) => setRole(Number(e.target.value) as UserRole)}
                  className="w-full rounded-xl border border-white/10 bg-zinc-900 px-4 py-2 text-sm text-white outline-none focus:border-amber-500/60"
                >
                  <option value={UserRole.Listener}>Người nghe (Listener)</option>
                  <option value={UserRole.Singer}>Ca sĩ (Singer / Artist Studio)</option>
                  <option value={UserRole.Producer}>Nhà sản xuất (Producer / Artist Studio)</option>
                  <option value={UserRole.Composer}>Nhạc sĩ (Composer / Artist Studio)</option>
                </select>
              </div>
              <button
                disabled={busy}
                className="w-full rounded-xl bg-amber-500 py-3 text-sm font-bold text-zinc-950 transition hover:bg-amber-400 disabled:opacity-60"
              >
                {busy ? 'Đang tạo tài khoản...' : 'Tạo tài khoản Cadenza'}
              </button>
            </form>
          )}

          {mode === 'forgot' && (
            <form onSubmit={handleForgot} className="space-y-4">
              <div className="flex items-center gap-2 text-sm font-medium text-zinc-200">
                <Mail className="h-4 w-4 text-amber-400" />
                Khôi phục mật khẩu qua Email
              </div>
              <p className="text-xs text-zinc-400">
                Nhập email đã đăng ký để nhận mã xác nhận 6 chữ số (có hiệu lực 15 phút).
              </p>
              <input
                required
                type="email"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                placeholder="you@example.com"
                className="w-full rounded-xl border border-white/10 bg-white/[0.05] px-4 py-2.5 text-sm text-white outline-none focus:border-amber-500/60"
              />
              <button
                disabled={busy}
                className="w-full rounded-xl bg-amber-500 py-3 text-sm font-bold text-zinc-950 transition hover:bg-amber-400 disabled:opacity-60"
              >
                {busy ? 'Đang gửi mã...' : 'Gửi mã xác nhận'}
              </button>
            </form>
          )}

          {mode === 'reset' && (
            <form onSubmit={handleReset} className="space-y-4">
              <div className="flex items-center gap-2 text-sm font-medium text-zinc-200">
                <KeyRound className="h-4 w-4 text-amber-400" />
                Đặt lại mật khẩu mới
              </div>
              <input
                required
                type="email"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                placeholder="Email"
                className="w-full rounded-xl border border-white/10 bg-white/[0.05] px-4 py-2.5 text-sm text-white outline-none focus:border-amber-500/60"
              />
              <input
                required
                value={resetCode}
                onChange={(e) => setResetCode(e.target.value)}
                placeholder="Mã xác nhận 6 số"
                className="w-full rounded-xl border border-white/10 bg-white/[0.05] px-4 py-2.5 text-sm text-white outline-none focus:border-amber-500/60"
              />
              <input
                required
                minLength={8}
                type="password"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                placeholder="Mật khẩu mới (≥ 8 ký tự)"
                className="w-full rounded-xl border border-white/10 bg-white/[0.05] px-4 py-2.5 text-sm text-white outline-none focus:border-amber-500/60"
              />
              <button
                disabled={busy}
                className="w-full rounded-xl bg-amber-500 py-3 text-sm font-bold text-zinc-950 transition hover:bg-amber-400 disabled:opacity-60"
              >
                {busy ? 'Đang cập nhật...' : 'Xác nhận đổi mật khẩu'}
              </button>
            </form>
          )}
        </div>
      </div>
    </div>
  );
};
