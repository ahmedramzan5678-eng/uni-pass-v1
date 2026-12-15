// Original line illustration built from a repeated colonnade and academic wings.
export function Campus() {
  const wing = (
    <g>
      <path
        d="M0 235H228V401H0ZM0 235l57-47h123l48 47M0 243H228M0 318H228M0 325H228M0 393H228"
        fill="#153e71"
      />
      {[0, 1, 2, 3, 4, 5].map((i) => (
        <g key={i} transform={'translate(' + (i * 36 + 13) + ' 259)'}>
          <path d="M0 44V10a10 10 0 0120 0v34ZM10 0V44M0 15H20M0 123V91a10 10 0 0120 0v32ZM10 81V123M0 98H20" />
          <path d="M-3 48H23M-3 127H23" />
        </g>
      ))}
    </g>
  )
  return (
    <svg className="campus" viewBox="0 0 800 490" aria-hidden>
      <defs>
        <pattern id="hatch" width="6" height="6" patternUnits="userSpaceOnUse">
          <path stroke="#8cc6ff" strokeOpacity=".3" d="M0 6L6 0" />
        </pattern>
      </defs>
      <g stroke="#8dc5ff" fill="none" strokeWidth="1.25" strokeLinejoin="round">
        <g opacity=".34">
          <circle cx="400" cy="316" r="290" strokeDasharray="3 8" />
          <circle cx="400" cy="316" r="257" />
          <path d="M0 155H800M0 130H800M130 93v325M670 93v325M400 0v450" strokeDasharray="4 8" />
          {[87, 165, 220, 250, 570, 630, 705].map((x, i) => (
            <path key={x} d={'M' + x + ' 294v-' + (i % 2 ? 120 : 80) + 'h35v130'} />
          ))}
        </g>
        <g fill="#acd9ff">
          {[
            [97, 119],
            [671, 155],
            [598, 64],
            [233, 84],
            [470, 16],
            [130, 155],
            [705, 99],
          ].map(([x, y]) => (
            <circle key={x} cx={x} cy={y} r="3" />
          ))}
        </g>
        <g transform="translate(0 8)">
          <g transform="translate(6 0)">{wing}</g>
          <g transform="translate(566 0)">{wing}</g>
          <path fill="#113765" d="M229 395V219H571V395Z" />
          <path
            d="M312 205V144H488V205M306 144H494V136H306ZM317 136Q319 75 379 61H421Q481 75 483 136Z"
            fill="#173f71"
          />
          <path d="M317 136Q319 75 379 61H421Q481 75 483 136Z" fill="url(#hatch)" />
          <path d="M352 136Q354 70 390 61M381 136L396 61M448 136Q446 70 410 61M419 136L404 61M378 61H422V53H378ZM386 53V30L400 17L414 30V53M386 31H414M393 31V53M407 31V53M400 17V1" />
          {Array.from({ length: 10 }, (_, i) => (
            <path key={i} d={'M' + (322 + i * 16) + ' 189v-30a6 6 0 0112 0v30'} />
          ))}
          <path fill="#133967" d="M205 238L400 148L595 238ZM219 238H581V250H219Z" />
          <path d="M238 230L400 157L562 230ZM306 212H370M430 212H494" />
          <circle cx="400" cy="200" r="22" />
          <circle cx="400" cy="200" r="17" />
          <path d="M400 188V200L410 206" />
          <path d="M370 395V304a30 30 0 0160 0V395M370 310H430M400 310V395M377 395V318H423V395" />
          {[232, 274, 316, 456, 498, 540].map((x) => (
            <g key={x} transform={'translate(' + x + ' 250)'}>
              <path
                d="M-5 0h34v9H-5ZM-2 9H26V16H-2ZM1 16H23L26 132H-2ZM-3 132H27V139H-3ZM-6 139H30V145H-6Z"
                fill="#214d7d"
              />
              <path d="M6 16L4 132M12 16V132M18 16L20 132" />
            </g>
          ))}
          <path d="M210 395H590V403H210ZM201 403H599V411H201ZM192 411H608V419H192ZM181 419H619V427H181ZM0 428H800M0 440H800M288 440L218 490M512 440L582 490M365 440L350 490M435 440L450 490M152 461H648" />
          {[20, 95, 153, 647, 705, 780].map((x, i) => (
            <g key={x} transform={'translate(' + x + ' 414) scale(' + (i % 2 ? 1 : 0.75) + ')'}>
              <path d="M0-156 Q-75-30 0-30Q75-30 0-156Z" fill="#113767" />
              <path d="M0 0V-120M0-51L23-74M0-68L-19-89M0-83L12-98" />
            </g>
          ))}
        </g>
      </g>
    </svg>
  )
}
