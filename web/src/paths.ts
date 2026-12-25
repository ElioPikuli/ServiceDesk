import { generatePath } from 'react-router'

/** The addresses of the pages. Links use these, so an address is written only once. */
export const paths = {
  newTicket: '/',
  ticketSent: '/sent',
  customerTicket: '/t/:token',
  login: '/staff/login',
  changePassword: '/staff/password',
  tickets: '/staff',
  ticket: '/staff/tickets/:id',
  users: '/staff/users',
}

export function customerTicketPath(token: string): string {
  return generatePath(paths.customerTicket, { token })
}

export function ticketPath(id: string): string {
  return generatePath(paths.ticket, { id })
}
