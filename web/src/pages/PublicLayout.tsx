import { Outlet } from 'react-router'
import { Layout } from '../components/Layout'
import { paths } from '../paths'

export function PublicLayout() {
  return (
    <Layout home={paths.newTicket}>
      <Outlet />
    </Layout>
  )
}
