namespace ServiceDesk.Api.Data.Entities;

public enum UserRole { Agent, Admin }

public enum TicketCategory { Repair, Return, Warranty, Delivery, Order, Other }

public enum TicketPriority { Low, Normal, High }

public enum TicketStatus { New, InProgress, WaitingForCustomer, Resolved, Closed }

public enum AuthorType { Customer, Agent }

public enum TicketEventType { StatusChanged, PriorityChanged, AssigneeChanged, LinkReplaced }
