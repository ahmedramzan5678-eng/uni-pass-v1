import { useLayoutEffect, useState } from 'react'
import crest from './crest.png'
export function Brand() {
  return (
    <div className="brand">
      <img src={crest} width="44" height="44" alt="" />
      UET Lahore
    </div>
  )
}
export function useTheme() {
  const [dark, set] = useState(() => {
    try {
      const saved = localStorage.getItem('unipass-theme')
      return saved
        ? saved === 'dark'
        : !!window.matchMedia?.('(prefers-color-scheme: dark)').matches
    } catch {
      return false
    }
  })
  useLayoutEffect(() => {
    document.documentElement.classList.toggle('dark', dark)
    document
      .querySelector('meta[name=theme-color]')
      ?.setAttribute('content', dark ? '#000000' : '#ffffff')
    try {
      localStorage.setItem('unipass-theme', dark ? 'dark' : 'light')
    } catch {
      /* Preference stays in memory when storage is disabled. */
    }
  }, [dark])
  return { dark, toggle: () => set((v) => !v) }
}
export type Theme = ReturnType<typeof useTheme>
