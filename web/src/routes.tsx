import { createBrowserRouter, type RouteObject } from 'react-router'
import { t } from './i18n'
import { CrashPage } from './pages/CrashPage'
import { CustomerTicketPage } from './pages/customer/CustomerTicketPage'
import { NewTicketPage } from './pages/customer/NewTicketPage'
import { TicketSentPage } from './pages/customer/TicketSentPage'
import { NotFoundPage } from './pages/NotFoundPage'
import { PlaceholderPage } from './pages/PlaceholderPage'
import { PublicLayout } from './pages/PublicLayout'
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
              { path: paths.login, element: <PlaceholderPage title={t.pages.login} /> },
              {
                Component: RequireLogin,
                children: [
                  { path: paths.changePassword, element: <PlaceholderPage title={t.pages.changePassword} /> },
                  { path: paths.tickets, element: <PlaceholderPage title={t.pages.tickets} /> },
                  { path: paths.ticket, element: <PlaceholderPage title={t.pages.ticket} /> },
                  {
                    Component: RequireAdmin,
                    children: [{ path: paths.users, element: <PlaceholderPage title={t.pages.users} /> }],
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
