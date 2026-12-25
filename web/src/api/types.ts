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

export type TicketCategory = 'Repair' | 'Return' | 'Warranty' | 'Delivery' | 'Order' | 'Other'
export type AuthorType = 'Customer' | 'Agent'

export interface OpenTicketRequest {
  customerName: string
  phone: string
  email: string
  category: TicketCategory
  subject: string
  description: string
}

export interface OpenTicketResponse {
  number: number
  token: string
}

/** A ticket as its customer sees it. */
export interface PublicTicket {
  number: number
  status: TicketStatus
  category: TicketCategory
  subject: string
  description: string
  createdAt: string
  messages: PublicMessage[]
}

export interface PublicMessage {
  authorType: AuthorType
  body: string
  createdAt: string
}
