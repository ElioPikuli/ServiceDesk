// The shapes the API sends and accepts. They mirror the C# types of the same names.

export type UserRole = 'Agent' | 'Admin'
export type TicketStatus = 'New' | 'InProgress' | 'WaitingForCustomer' | 'Resolved' | 'Closed'
export type TicketPriority = 'Low' | 'Normal' | 'High'

export interface StaffSession {
  id: string
  name: string
  email: string
  role: UserRole
  mustChangePassword: boolean
  csrfToken: string
}
