import React, { useEffect, useState } from 'react';
import { toLocalFallbackAssetUrl } from '../api/client';

export const AmbientGlow: React.FC<{ imageUrl?: string | null }> = ({ imageUrl }) => {
  const [colors, setColors] = useState<[string, string]>(['rgba(245, 158, 11, 0.22)', 'rgba(56, 189, 248, 0.14)']);

  useEffect(() => {
    if (!imageUrl) return;
    const img = new Image();
    img.crossOrigin = 'anonymous';
    img.onload = () => {
      try {
        const canvas = document.createElement('canvas');
        canvas.width = 16;
        canvas.height = 16;
        const ctx = canvas.getContext('2d');
        if (!ctx) return;
        ctx.drawImage(img, 0, 0, 16, 16);
        const data = ctx.getImageData(0, 0, 16, 16).data;
        let r1 = 0, g1 = 0, b1 = 0, c1 = 0;
        let r2 = 0, g2 = 0, b2 = 0, c2 = 0;
        for (let i = 0; i < data.length; i += 4) {
          const r = data[i], g = data[i + 1], b = data[i + 2];
          if ((i / 4) % 16 < 8) {
            r1 += r; g1 += g; b1 += b; c1++;
          } else {
            r2 += r; g2 += g; b2 += b; c2++;
          }
        }
        if (c1 && c2) {
          setColors([
            `rgba(${Math.round(r1 / c1)}, ${Math.round(g1 / c1)}, ${Math.round(b1 / c1)}, 0.28)`,
            `rgba(${Math.round(r2 / c2)}, ${Math.round(g2 / c2)}, ${Math.round(b2 / c2)}, 0.18)`,
          ]);
        }
      } catch {
        // ignore CORS canvas taint fallback
      }
    };
    let triedFallback = false;
    img.onerror = () => {
      if (triedFallback) return;
      const fallback = toLocalFallbackAssetUrl(imageUrl);
      if (fallback && fallback !== imageUrl) {
        triedFallback = true;
        img.src = fallback;
      }
    };
    img.src = imageUrl;
  }, [imageUrl]);

  return (
    <div
      className="pointer-events-none fixed inset-0 z-0 transition-all duration-1000"
      style={{
        background: `
          radial-gradient(62% 52% at 18% 12%, ${colors[0]} 0%, transparent 70%),
          radial-gradient(55% 48% at 86% 80%, ${colors[1]} 0%, transparent 72%),
          #09090b
        `,
      }}
    />
  );
};
