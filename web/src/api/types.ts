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

export interface StaffMember {
  id: string
  name: string
}

export interface TicketListItem {
  id: string
  number: number
  customerName: string
  subject: string
  category: TicketCategory
  status: TicketStatus
  priority: TicketPriority
  assignee: StaffMember | null
  createdAt: string
  updatedAt: string
  unansweredSince: string | null
}

export interface TicketListResponse {
  total: number
  page: number
  pageSize: number
  items: TicketListItem[]
}

export interface StaffMessage {
  id: string
  authorType: AuthorType
  /** Null when the customer wrote the message. */
  author: StaffMember | null
  body: string
  isInternal: boolean
  createdAt: string
}

export interface HistoryEntry {
  type: 'StatusChanged' | 'PriorityChanged' | 'AssigneeChanged' | 'LinkReplaced'
  /** Null when the customer caused the change. */
  actor: StaffMember | null
  oldValue: string | null
  newValue: string | null
  createdAt: string
}

export interface TicketDetails extends TicketListItem {
  /** Sent back with every change, so the API can refuse one that is based on an old version. */
  version: number
  email: string
  phone: string
  description: string
  nextStatuses: TicketStatus[]
  closedAt: string | null
  messages: StaffMessage[]
  history: HistoryEntry[]
}

export interface UserDetails {
  id: string
  name: string
  email: string
  role: UserRole
  active: boolean
  mustChangePassword: boolean
}
