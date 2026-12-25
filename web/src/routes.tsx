import { createBrowserRouter, type RouteObject } from 'react-router'
import { CrashPage } from './pages/CrashPage'
import { CustomerTicketPage } from './pages/customer/CustomerTicketPage'
import { NewTicketPage } from './pages/customer/NewTicketPage'
import { TicketSentPage } from './pages/customer/TicketSentPage'
import { NotFoundPage } from './pages/NotFoundPage'
import { PublicLayout } from './pages/PublicLayout'
import { ChangePasswordPage } from './pages/staff/ChangePasswordPage'
import { LoginPage } from './pages/staff/LoginPage'
import { TicketPage } from './pages/staff/ticket/TicketPage'
import { TicketListPage } from './pages/staff/TicketListPage'
import { UsersPage } from './pages/staff/UsersPage'
import { StaffLayout } from './pages/StaffLayout'
import { paths } from './paths'
import { RequireAdmin, RequireLogin } from './session/guards'
import { SessionProvider } from './session/SessionProvider'

// Left out of the production build.
const devRoutes: RouteObject[] = import.meta.env.DEV
  ? [{ path: '/dev/components', lazy: async () => ({ Component: (await import('./dev/ComponentsPage')).default }) }]
  : []

export const router = createBrowserRouter([
  {
    ErrorBoundary: CrashPage,
    // Shown for the moment it takes to load a page's code. An empty page flickers less than a message.
    HydrateFallback: () => null,
    children: [
      {
        Component: PublicLayout,
        children: [
          { path: paths.newTicket, Component: NewTicketPage },
          { path: paths.ticketSent, Component: TicketSentPage },
          { path: paths.customerTicket, Component: CustomerTicketPage },
          ...devRoutes,
          { path: '*', element: <NotFoundPage /> },
        ],
      },
      {
        Component: SessionProvider,
        children: [
          {
            Component: StaffLayout,
            children: [
              { path: paths.login, Component: LoginPage },
              {
                Component: RequireLogin,
                children: [
                  { path: paths.changePassword, Component: ChangePasswordPage },
                  { path: paths.tickets, Component: TicketListPage },
                  { path: paths.ticket, Component: TicketPage },
                  {
                    Component: RequireAdmin,
                    children: [{ path: paths.users, Component: UsersPage }],
                  },
                  { path: `${paths.tickets}/*`, element: <NotFoundPage forStaff /> },
                ],
              },
            ],
          },
        ],
      },
    ],
  },
])
