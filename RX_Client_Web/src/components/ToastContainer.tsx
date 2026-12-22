import React from 'react';
import { CheckCircle2, Info, XCircle } from 'lucide-react';
import { useApp } from '../context/AppContext';

export const ToastContainer: React.FC = () => {
  const { toasts } = useApp();
  if (toasts.length === 0) return null;

  return (
    <div className="pointer-events-none fixed bottom-28 right-6 z-50 flex flex-col gap-2">
      {toasts.map((t) => (
        <div
          key={t.id}
          className={`glass flex items-center gap-2.5 rounded-xl px-4 py-3 text-xs font-medium shadow-2xl ${
            t.type === 'error'
              ? 'border-rose-500/40 text-rose-200'
              : t.type === 'success'
              ? 'border-emerald-500/40 text-emerald-200'
              : 'border-amber-500/35 text-amber-100'
          }`}
        >
          {t.type === 'error' ? (
            <XCircle className="h-4 w-4 shrink-0 text-rose-400" />
          ) : t.type === 'success' ? (
            <CheckCircle2 className="h-4 w-4 shrink-0 text-emerald-400" />
          ) : (
            <Info className="h-4 w-4 shrink-0 text-amber-400" />
          )}
          <span>{t.text}</span>
        </div>
      ))}
    </div>
  );
};
