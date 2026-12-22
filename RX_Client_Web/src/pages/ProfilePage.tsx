import React, { useState } from 'react';
import { BadgeCheck, Camera, Check, Crown, Sparkles } from 'lucide-react';
import { api } from '../api/client';
import { useApp } from '../context/AppContext';
import { SubscriptionPlanDto } from '../types';
import { formatNumber, formatVnd, roleLabel } from '../utils/format';

const PAYMENT_METHODS = ['MoMo', 'Visa', 'MasterCard', 'PayPal', 'ZaloPay', 'Chuyển khoản ngân hàng'];

export const ProfilePage: React.FC = () => {
  const { profile, plans, refreshProfile, notify } = useApp();
  const [selectedPlan, setSelectedPlan] = useState<SubscriptionPlanDto | null>(null);
  const [method, setMethod] = useState(PAYMENT_METHODS[0]);
  const [paying, setPaying] = useState(false);

  if (!profile) return null;

  const handleAvatarChange = async (file?: File | null) => {
    if (!file) return;
    try {
      await api.uploadAvatar(file);
      await refreshProfile();
      notify('Cập nhật ảnh đại diện thành công!', 'success');
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Lỗi tải ảnh đại diện.', 'error');
    }
  };

  const handleUpgrade = async () => {
    if (!selectedPlan) return;
    setPaying(true);
    try {
      const res = await api.upgradePlan(selectedPlan.id, method);
      await refreshProfile();
      setSelectedPlan(null);
      notify(res.message || `Đã nâng cấp lên gói ${selectedPlan.name}!`, 'success');
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Thanh toán thất bại.', 'error');
    } finally {
      setPaying(false);
    }
  };

  return (
    <div className="space-y-8 pb-12">
      {/* Header Card */}
      <div className="glass flex flex-col items-center gap-6 rounded-3xl p-7 sm:flex-row">
        <label className="group relative h-28 w-28 shrink-0 cursor-pointer overflow-hidden rounded-full ring-2 ring-amber-400/50">
          {profile.profileImageUrl ? (
            <img src={profile.profileImageUrl} alt={profile.username} className="h-full w-full object-cover" />
          ) : (
            <div className="flex h-full w-full items-center justify-center bg-amber-500 text-3xl font-bold text-zinc-950">
              {profile.username.charAt(0).toUpperCase()}
            </div>
          )}
          <div className="absolute inset-0 flex items-center justify-center bg-black/55 opacity-0 transition group-hover:opacity-100">
            <Camera className="h-6 w-6 text-white" />
          </div>
          <input
            type="file"
            accept="image/*"
            className="hidden"
            onChange={(e) => void handleAvatarChange(e.target.files?.[0])}
          />
        </label>

        <div className="min-w-0 flex-1 text-center sm:text-left">
          <div className="flex flex-wrap items-center justify-center gap-2 sm:justify-start">
            <h2 className="font-[var(--font-display)] text-3xl font-bold text-white">{profile.username}</h2>
            {profile.isVerified && <BadgeCheck className="h-6 w-6 text-amber-400" />}
            <span className="rounded-full border border-white/15 bg-white/5 px-2.5 py-0.5 text-xs font-medium text-zinc-300">
              {roleLabel(profile.role)}
            </span>
          </div>
          <p className="mt-1 text-sm text-zinc-400">{profile.email || 'Chưa liên kết email'}</p>
          {profile.isArtist && (
            <p className="mt-2 max-w-xl text-xs leading-relaxed text-zinc-300">
              {profile.bio || 'Chưa có tiểu sử nghệ sĩ.'} • <span className="font-semibold text-amber-300">{formatNumber(profile.followersCount)}</span> người theo dõi
            </p>
          )}
          <p className="mt-3 text-xs text-zinc-400">
            Gói hiện tại: <strong className="text-amber-300">{profile.planName}</strong> ({profile.maxBitrate} kbps)
            {profile.subscriptionExpireDate
              ? ` • Hết hạn ${new Date(profile.subscriptionExpireDate).toLocaleDateString('vi-VN')}`
              : ' • Vĩnh viễn'}
          </p>
        </div>
      </div>

      {/* Subscription Comparison */}
      <section>
        <div className="mb-4">
          <h3 className="flex items-center gap-2 text-xl font-bold text-white">
            <Crown className="h-5 w-5 text-amber-400" />
            Gói thành viên Cadenza
          </h3>
          <p className="text-sm text-zinc-400">Nâng cấp chất lượng âm thanh Lossless và mở khóa bản Demo độc quyền.</p>
        </div>

        <div className="grid grid-cols-1 gap-5 md:grid-cols-3">
          {plans.map((plan) => {
            const isCurrent = profile.planId === plan.id;
            const isGold = plan.id >= 3;
            const isPro = plan.id === 2;
            return (
              <div
                key={plan.id}
                className={`glass flex flex-col justify-between rounded-3xl p-6 transition ${
                  isGold
                    ? 'border-amber-400/50 bg-amber-500/[0.08]'
                    : isPro
                    ? 'border-emerald-400/40 bg-emerald-500/[0.06]'
                    : ''
                }`}
              >
                <div>
                  <div className="flex items-center justify-between">
                    <span
                      className={`text-sm font-bold uppercase tracking-wider ${
                        isGold ? 'text-amber-300' : isPro ? 'text-emerald-300' : 'text-zinc-300'
                      }`}
                    >
                      {plan.name}
                    </span>
                    {isGold ? (
                      <Crown className="h-5 w-5 text-amber-400" />
                    ) : isPro ? (
                      <Sparkles className="h-5 w-5 text-emerald-400" />
                    ) : null}
                  </div>
                  <p className="mt-3 text-2xl font-extrabold text-white">{formatVnd(plan.price)}</p>
                  <p className="mt-2 text-xs leading-relaxed text-zinc-400">{plan.description}</p>
                  <ul className="mt-5 space-y-2 text-xs text-zinc-200">
                    <li className="flex items-center gap-2">
                      <Check className="h-3.5 w-3.5 text-emerald-400" />
                      Bitrate tối đa: <strong>{plan.maxBitrate} kbps</strong>
                    </li>
                    <li className="flex items-center gap-2">
                      <Check className="h-3.5 w-3.5 text-emerald-400" />
                      Equalizer 10 băng tần &amp; Mashup AI
                    </li>
                    <li className={`flex items-center gap-2 ${plan.allowExclusiveContent ? 'text-amber-200' : 'text-zinc-500 line-through'}`}>
                      <Check className="h-3.5 w-3.5 text-amber-400" />
                      Nghe bài hát Độc quyền Audiophile
                    </li>
                  </ul>
                </div>

                <button
                  onClick={() => setSelectedPlan(plan)}
                  className={`mt-6 w-full rounded-xl py-2.5 text-xs font-bold transition ${
                    isCurrent
                      ? 'border border-white/15 bg-white/10 text-white hover:bg-white/15'
                      : isGold
                      ? 'bg-amber-500 text-zinc-950 hover:bg-amber-400'
                      : isPro
                      ? 'bg-emerald-500 text-zinc-950 hover:bg-emerald-400'
                      : 'border border-white/10 bg-white/5 text-zinc-300 hover:bg-white/10'
                  }`}
                >
                  {isCurrent ? 'Gói hiện tại (Gia hạn)' : `Chọn gói ${plan.name}`}
                </button>
              </div>
            );
          })}
        </div>
      </section>

      {/* Payment Modal */}
      {selectedPlan && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/70 p-4 backdrop-blur-sm">
          <div className="glass w-full max-w-md space-y-4 rounded-2xl p-6 shadow-2xl">
            <h3 className="text-lg font-bold text-white">Xác nhận nâng cấp: {selectedPlan.name}</h3>
            <p className="text-sm text-zinc-300">
              Số tiền thanh toán mô phỏng: <strong className="text-amber-300">{formatVnd(selectedPlan.price)}</strong>
            </p>
            <div>
              <label className="mb-1.5 block text-xs text-zinc-400">Phương thức thanh toán</label>
              <select
                value={method}
                onChange={(e) => setMethod(e.target.value)}
                className="w-full rounded-xl border border-white/10 bg-zinc-900 px-3.5 py-2.5 text-sm text-white"
              >
                {PAYMENT_METHODS.map((m) => (
                  <option key={m} value={m}>{m}</option>
                ))}
              </select>
            </div>
            <div className="flex justify-end gap-2 pt-2">
              <button
                onClick={() => setSelectedPlan(null)}
                className="rounded-xl border border-white/10 px-4 py-2 text-xs text-zinc-300"
              >
                Hủy
              </button>
              <button
                disabled={paying}
                onClick={handleUpgrade}
                className="rounded-xl bg-amber-500 px-5 py-2 text-xs font-bold text-zinc-950 disabled:opacity-60"
              >
                {paying ? 'Đang xử lý...' : 'Thanh toán & Kích hoạt'}
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
};
