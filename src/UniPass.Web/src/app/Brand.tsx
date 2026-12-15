import { useEffect, useState } from 'react'
export function Brand() {
  return (
    <div className="brand">
      <svg viewBox="0 0 44 44" aria-hidden>
        <path
          d="M7 10v13a15 15 0 0030 0V10M16 15v8a6 6 0 0012 0V8"
          stroke="currentColor"
          strokeWidth="4.3"
          strokeLinecap="round"
          fill="none"
        />
        <g fill="#72ccff">
          <circle cx="7" cy="6" r="3.5" />
          <circle cx="16" cy="11" r="3.5" />
          <circle cx="28" cy="5" r="3.5" />
          <circle cx="37" cy="7" r="3.5" />
        </g>
      </svg>
      UniPass
    </div>
  )
}
export function useTheme() {
  const [dark, set] = useState(() => {
    try {
      return localStorage.getItem('unipass-theme') === 'dark'
    } catch {
      return false
    }
  })
  useEffect(() => {
    document.documentElement.classList.toggle('dark', dark)
    try {
      localStorage.setItem('unipass-theme', dark ? 'dark' : 'light')
    } catch {
      /* Preference stays in memory when storage is disabled. */
    }
  }, [dark])
  return { dark, toggle: () => set((v) => !v) }
}
export type Theme = ReturnType<typeof useTheme>
