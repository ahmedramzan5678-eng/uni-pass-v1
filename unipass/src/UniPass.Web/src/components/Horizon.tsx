import { useId } from 'react'
import './horizon.css'

// Static contour geometry. Only the layer transforms move, never the individual paths.
const waves = Array.from({ length: 64 }, (_, i) => {
  const t = i / 63
  return (
    <path
      key={i}
      opacity={0.18 + 0.58 * Math.pow(Math.cos(t * Math.PI * 1.5), 2)}
      d={
        'M-25 ' +
        (334 - 188 * t) +
        ' C310 ' +
        (62 + t * 445) +
        ' 444 ' +
        (582 - 134 * t) +
        ' 817 ' +
        (336 - 120 * t) +
        ' S1260 ' +
        (62 + 565 * t) +
        ' 1535 ' +
        (318 - 252 * t)
      }
    />
  )
})
const sweeps = Array.from({ length: 44 }, (_, i) => {
  const t = i / 43
  return (
    <path
      key={i}
      opacity={0.12 + 0.58 * Math.pow(t, 3)}
      d={
        'M-25 ' +
        (359 + 98 * t) +
        ' C300 ' +
        (433 - 168 * t) +
        ' 700 ' +
        (78 + t * 470) +
        ' 1052 ' +
        (295 - 95 * t) +
        ' S1428 ' +
        (395 - t * 425) +
        ' 1535 ' +
        (93 + 268 * t)
      }
    />
  )
})
const sparks = Array.from({ length: 106 }, (_, i) => (
  <circle
    key={i}
    cx={((i * 137.47) % 1) * 1500}
    cy={((i * i * 0.4137) % 1) * 407 + 28}
    r={i % 8 === 0 ? 1.65 : 0.85}
    opacity={0.15 + (i % 7) * 0.11}
  />
))
export function Horizon() {
  const id = useId()
  return (
    <div className="horizon" aria-hidden>
      <svg viewBox="0 0 1500 500" preserveAspectRatio="none">
        <defs>
          <linearGradient id={id} x1="0" y1=".1" x2="1" y2=".3">
            {[
              '#9476ff',
              '#81bdff',
              '#b693ff',
              '#797eff',
              '#99e2ff',
              '#e3d0ff',
              '#9069ff',
              '#8ec3ff',
            ].map((color, i) => (
              <stop key={i} offset={i / 7} stopColor={color} />
            ))}
          </linearGradient>
        </defs>
        <g fill="none" stroke={'url(#' + id + ')'} strokeWidth=".92">
          {waves}
        </g>
        <g fill="none" stroke={'url(#' + id + ')'} strokeWidth="1.15">
          {sweeps}
        </g>
        <g fill="currentColor">{sparks}</g>
      </svg>
    </div>
  )
}
