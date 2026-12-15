import { it, expect, vi } from 'vitest'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { Shell } from '@/app/Shell'
import { roles, pages, path } from '@/app/navigation'
import { Tabs, Pager, Select, DateField } from './ui'
it.each(roles)('limits navigation and opens search for %s', async (role) => {
  const toggle = vi.fn(),
    user = userEvent.setup()
  render(
    <MemoryRouter initialEntries={[path(role)]}>
      <Shell
        email="isolated@example.invalid"
        role={role}
        theme={{ dark: false, toggle }}
        logout={vi.fn()}
      >
        Content
      </Shell>
    </MemoryRouter>,
  )
  for (const link of screen.getAllByRole('link'))
    expect(
      link.getAttribute('href') === '#content' ||
        pages(role).some(([k]) => path(role, k) === link.getAttribute('href')),
    ).toBe(true)
  await user.click(screen.getByLabelText('Use dark theme'))
  expect(toggle).toHaveBeenCalledOnce()
  await user.click(screen.getByLabelText('Collapse navigation'))
  expect(screen.getByLabelText('Expand navigation')).toBeVisible()
  await user.click(screen.getByLabelText('Find a page'))
  await user.type(screen.getByLabelText('Search pages'), 'nothingmatches')
  expect(screen.getByText('No pages found')).toBeVisible()
  await user.keyboard('{Escape}')
  expect(screen.queryByRole('dialog')).toBeNull()
})
it('steps between tabs by keyboard and enforces page bounds', async () => {
  const move = vi.fn(),
    user = userEvent.setup()
  render(
    <>
      <Tabs items={{ Summary: 'Summary panel', History: 'History panel' }} />
      <Pager page={1} total={2} move={move} />
      <label>
        Group
        <Select>
          <option>A</option>
          <option>B</option>
        </Select>
      </label>
      <DateField label="Day" />
    </>,
  )
  await user.click(screen.getByText('Summary'))
  await user.keyboard('{ArrowRight}')
  expect(screen.getByText('History panel')).toBeVisible()
  expect(screen.getByLabelText('Previous page')).toBeDisabled()
  await user.click(screen.getByLabelText('Next page'))
  expect(move).toHaveBeenCalledWith(2)
  await user.selectOptions(screen.getByLabelText('Group'), 'B')
  expect(screen.getByLabelText('Group')).toHaveValue('B')
  await user.type(screen.getByLabelText('Day'), '2026-12-10')
  expect(screen.getByLabelText('Day')).toHaveValue('2026-12-10')
})
