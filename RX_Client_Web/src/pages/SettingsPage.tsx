import React, { useState } from 'react';
import { KeyRound, Mail, RotateCcw, Sliders, Sparkles, UserCog } from 'lucide-react';
import { api } from '../api/client';
import { EQ_LABELS, EQ_PRESETS } from '../audio/WebAudioEngine';
import { useApp } from '../context/AppContext';

export const SettingsPage: React.FC = () => {
  const {
    eqGains,
    setEqBand,
    applyEqPreset,
    profile,
    refreshProfile,
    notify,
    ambientGlowEnabled,
    toggleAmbientGlow,
  } = useApp();

  const [newUsername, setNewUsername] = useState(profile?.username || '');
  const [newEmail, setNewEmail] = useState(profile?.email || '');
  const [oldPass, setOldPass] = useState('');
  const [newPass, setNewPass] = useState('');

  const handleUsername = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      const res = await api.changeUsername(newUsername.trim());
      await refreshProfile();
      notify(res.message || 'Đã đổi tên đăng nhập!', 'success');
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Lỗi đổi tên đăng nhập.', 'error');
    }
  };

  const handleEmail = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      const res = await api.updateEmail(newEmail.trim());
      await refreshProfile();
      notify(res.message || 'Đã cập nhật email!', 'success');
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Lỗi cập nhật email.', 'error');
    }
  };

  const handlePassword = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      const res = await api.changePassword(oldPass, newPass);
      setOldPass('');
      setNewPass('');
      notify(res.message || 'Đổi mật khẩu thành công!', 'success');
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Lỗi đổi mật khẩu.', 'error');
    }
  };

  return (
    <div className="space-y-8 pb-12">
      <div>
        <h2 className="font-[var(--font-display)] text-3xl font-bold text-white sm:text-4xl">
          Cài đặt &amp; Equalizer
        </h2>
        <p className="mt-1 text-sm text-zinc-400">
          Tinh chỉnh âm sắc với bộ lọc DSP 10 băng tần BiquadFilterNode và quản lý bảo mật tài khoản.
        </p>
      </div>

      {/* Appearance & Effects */}
      <section className="glass flex flex-wrap items-center justify-between gap-4 rounded-3xl p-6">
        <div className="flex items-center gap-3">
          <div className="flex h-10 w-10 items-center justify-center rounded-xl border border-amber-500/30 bg-amber-500/15 text-amber-400">
            <Sparkles className="h-5 w-5" />
          </div>
          <div>
            <h3 className="text-base font-bold text-white">Giao diện &amp; Hiệu ứng</h3>
            <p className="text-xs text-zinc-400">
              Quầng sáng đổi màu theo ảnh bìa bài đang phát (tắt để dùng nền đen tuyền #09090B)
            </p>
          </div>
        </div>

        <button
          type="button"
          onClick={toggleAmbientGlow}
          className={`inline-flex items-center gap-2 rounded-full border px-4 py-2 text-xs font-bold transition ${
            ambientGlowEnabled
              ? 'border-amber-400/50 bg-amber-500 text-zinc-950 hover:bg-amber-400'
              : 'border-white/15 bg-white/[0.05] text-zinc-300 hover:bg-white/10'
          }`}
        >
          <Sparkles className="h-3.5 w-3.5" />
          {ambientGlowEnabled ? 'Quầng sáng: ĐANG BẬT' : 'Quầng sáng: ĐÃ TẮT'}
        </button>
      </section>

      {/* 10-Band Equalizer */}
      <section className="glass rounded-3xl p-6">
        <div className="mb-5 flex flex-wrap items-center justify-between gap-3">
          <div className="flex items-center gap-2.5">
            <Sliders className="h-5 w-5 text-amber-400" />
            <div>
              <h3 className="text-lg font-bold text-white">Bộ chỉnh âm 10 băng tần (EQ)</h3>
              <p className="text-xs text-zinc-400">Áp dụng thời gian thực cho cả nhạc thường lẫn Live Karaoke Stem</p>
            </div>
          </div>

          <div className="flex flex-wrap gap-2">
            {Object.keys(EQ_PRESETS).map((preset) => (
              <button
                key={preset}
                onClick={() => applyEqPreset(preset)}
                className="rounded-full border border-white/10 bg-white/[0.04] px-3 py-1.5 text-xs font-medium text-zinc-200 transition hover:border-amber-400/50 hover:bg-amber-500/15 hover:text-amber-200"
              >
                {preset}
              </button>
            ))}
            <button
              onClick={() => applyEqPreset('Mặc định')}
              className="inline-flex items-center gap-1 rounded-full border border-white/10 px-3 py-1.5 text-xs text-zinc-400 hover:text-white"
            >
              <RotateCcw className="h-3 w-3" />
              Đặt lại
            </button>
          </div>
        </div>

        <div className="flex items-end justify-between gap-2 overflow-x-auto rounded-2xl bg-black/30 px-4 py-6">
          {EQ_LABELS.map((label, idx) => (
            <div key={label} className="flex min-w-[44px] flex-col items-center gap-3">
              <span className="text-[11px] font-semibold tabular-nums text-amber-300">
                {eqGains[idx] > 0 ? `+${eqGains[idx]}` : eqGains[idx]} dB
              </span>
              <input
                type="range"
                min={-15}
                max={15}
                step={1}
                value={eqGains[idx]}
                onChange={(e) => setEqBand(idx, Number(e.target.value))}
                className="eq-vertical"
              />
              <span className="text-[11px] font-medium text-zinc-400">{label}</span>
            </div>
          ))}
        </div>
      </section>

      {/* Account Management */}
      <div className="grid grid-cols-1 gap-6 lg:grid-cols-3">
        <form onSubmit={handleUsername} className="glass space-y-3 rounded-3xl p-5">
          <div className="flex items-center gap-2 text-sm font-bold text-white">
            <UserCog className="h-4 w-4 text-amber-400" />
            Đổi tên đăng nhập
          </div>
          <input
            required
            value={newUsername}
            onChange={(e) => setNewUsername(e.target.value)}
            className="w-full rounded-xl border border-white/10 bg-white/[0.05] px-3.5 py-2 text-sm text-white outline-none focus:border-amber-400"
          />
          <button className="w-full rounded-xl bg-amber-500/20 py-2 text-xs font-bold text-amber-200 hover:bg-amber-500 hover:text-zinc-950">
            Cập nhật tên
          </button>
        </form>

        <form onSubmit={handleEmail} className="glass space-y-3 rounded-3xl p-5">
          <div className="flex items-center gap-2 text-sm font-bold text-white">
            <Mail className="h-4 w-4 text-amber-400" />
            Liên kết / Cập nhật Email
          </div>
          <input
            required
            type="email"
            value={newEmail}
            onChange={(e) => setNewEmail(e.target.value)}
            className="w-full rounded-xl border border-white/10 bg-white/[0.05] px-3.5 py-2 text-sm text-white outline-none focus:border-amber-400"
          />
          <button className="w-full rounded-xl bg-amber-500/20 py-2 text-xs font-bold text-amber-200 hover:bg-amber-500 hover:text-zinc-950">
            Lưu Email
          </button>
        </form>

        <form onSubmit={handlePassword} className="glass space-y-3 rounded-3xl p-5">
          <div className="flex items-center gap-2 text-sm font-bold text-white">
            <KeyRound className="h-4 w-4 text-amber-400" />
            Đổi mật khẩu
          </div>
          <input
            required
            type="password"
            value={oldPass}
            onChange={(e) => setOldPass(e.target.value)}
            placeholder="Mật khẩu hiện tại"
            className="w-full rounded-xl border border-white/10 bg-white/[0.05] px-3.5 py-2 text-sm text-white outline-none focus:border-amber-400"
          />
          <input
            required
            minLength={6}
            type="password"
            value={newPass}
            onChange={(e) => setNewPass(e.target.value)}
            placeholder="Mật khẩu mới (≥ 6 ký tự)"
            className="w-full rounded-xl border border-white/10 bg-white/[0.05] px-3.5 py-2 text-sm text-white outline-none focus:border-amber-400"
          />
          <button className="w-full rounded-xl bg-amber-500/20 py-2 text-xs font-bold text-amber-200 hover:bg-amber-500 hover:text-zinc-950">
            Đổi mật khẩu
          </button>
        </form>
      </div>
    </div>
  );
};
