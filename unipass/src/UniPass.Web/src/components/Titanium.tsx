import { offlineDemo } from '@/demo/mode'
import { useEffect, useId, useRef, type PointerEvent } from 'react'
import { ArrowUpRight, RotateCw } from 'lucide-react'
import crest from '@/app/crest.png'
import './titanium.css'

// A family of rotated ellipses, engraved as one continuous interference pattern.
const etching = Array.from({ length: 144 }, (_, i) => {
  const a = (i * Math.PI) / 72
  const x = 200 + 83 * Math.cos(a),
    y = 200 + 83 * Math.sin(a)
  return (
    <ellipse
      key={i}
      transform={'translate(' + x + ' ' + y + ') rotate(' + (i * 2.5 + 37 * Math.cos(a * 3)) + ')'}
      rx="96"
      ry="55"
    />
  )
})
function Foil() {
  const id = useId()
  return (
    <svg className="foil" viewBox="0 0 400 400" aria-hidden>
      <defs>
        <linearGradient id={id} x1=".2" y1="0" x2=".86" y2=".94">
          {[
            '#7060ca',
            '#80c4ff',
            '#f0fcff',
            '#a99af8',
            '#7075ee',
            '#9edaff',
            '#eee0ff',
            '#9977ff',
            '#8a99fa',
          ].map((color, i) => (
            <stop key={i} offset={i / 8} stopColor={color} />
          ))}
        </linearGradient>
      </defs>
      <g stroke={'url(#' + id + ')'} fill="none" strokeWidth="1.25">
        {etching}
      </g>
    </svg>
  )
}

function tilt(e: PointerEvent<HTMLElement>) {
  if (window.matchMedia?.('(prefers-reduced-motion: reduce)').matches) return
  const el = e.currentTarget,
    r = el.getBoundingClientRect()
  const x = Math.max(-0.5, Math.min(0.5, (e.clientX - r.left) / r.width - 0.5))
  const y = Math.max(-0.5, Math.min(0.5, (e.clientY - r.top) / r.height - 0.5))
  el.style.setProperty('--rx', -y * 24 + 'deg')
  el.style.setProperty('--ry', x * 31 + 'deg')
  el.style.setProperty('--shine', 50 + x * 116 + '%')
  el.style.setProperty('--light-y', 40 + y * 110 + '%')
}
function reset(e: PointerEvent<HTMLElement>) {
  for (const k of ['--rx', '--ry', '--shine', '--light-y']) e.currentTarget.style.removeProperty(k)
}
export const reflection = {
  onPointerMove: tilt,
  onPointerLeave: reset,
  onPointerCancel: reset,
  onPointerUp: reset,
}

export function Titanium({
  name,
  number,
  email,
  back = false,
  expanded = false,
}: {
  name?: string
  number?: string
  email?: string
  back?: boolean
  expanded?: boolean
}) {
  const ref = useRef<HTMLSpanElement>(null)
  useEffect(() => {
    const el = ref.current
    if (!el || expanded || !window.matchMedia) return
    const media = window.matchMedia('(prefers-reduced-motion: reduce)')
    let frame = 0
    const paint = () => {
      frame = 0
      const r = (el.parentElement ?? el).getBoundingClientRect()
      const t = media.matches
        ? 0
        : Math.min(
            1,
            Math.max(
              0,
              (Math.min(innerHeight * 0.25, scrollY) - r.top) / (r.height + innerHeight * 0.25),
            ),
          )
      el.style.setProperty('--travel', String(t))
    }
    const schedule = () => {
      if (!frame) frame = requestAnimationFrame(paint)
    }
    media.addEventListener('change', schedule)
    window.addEventListener('scroll', schedule, { passive: true })
    window.addEventListener('resize', schedule)
    return () => {
      cancelAnimationFrame(frame)
      media.removeEventListener('change', schedule)
      window.removeEventListener('scroll', schedule)
      window.removeEventListener('resize', schedule)
    }
  }, [expanded])
  return (
    <span className="float-frame" ref={ref}>
      <span className="metal">
        <span className={'pass-turn' + (back ? ' turned' : '')}>
          <span className="pass-side" aria-hidden={back}>
            <Foil />
            <span className="pass-seal">
              <img src={crest} alt="" />
              <span>
                <strong>UET Lahore</strong>
                <span className="pass-cap">
                  {name ? (offlineDemo ? 'Sample pass' : 'Student pass') : 'Campus portal'}
                </span>
              </span>
              {name && (expanded ? <RotateCw /> : <ArrowUpRight />)}
            </span>
            <span className="pass-name">{name || 'UniPass'}</span>
            <span className="pass-foot">{number || 'University of Engineering & Technology'}</span>
          </span>
          {expanded && (
            <span className="pass-side reverse" aria-hidden={!back}>
              <span className="pass-cap">
                University account <RotateCw />
              </span>
              <span className="pass-name">{email}</span>
              <span className="pass-foot">
                {offlineDemo ? 'Sample · No access' : 'Student · UET Lahore'}
              </span>
            </span>
          )}
        </span>
      </span>
    </span>
  )
}
