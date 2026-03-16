export type TicketStatus = 'New' | 'InProgress' | 'Resolved' | 'Closed';
export type TicketPriority = 'Low' | 'Medium' | 'High' | 'Critical';

export interface TicketCategory {
  id: string;
  name: string;
}

export interface TicketSummary {
  id: string;
  title: string;
  categoryId: string;
  categoryName: string;
  priority: TicketPriority;
  status: TicketStatus;
  requesterId: string;
  assignedAgentId: string | null;
  createdAt: string;
  updatedAt: string;
  resolutionDueAt: string | null;
}

export interface TicketDetails {
  id: string;
  title: string;
  description: string;
  categoryId: string;
  categoryName: string;
  priority: TicketPriority;
  status: TicketStatus;
  requesterId: string;
  assignedAgentId: string | null;
  createdAt: string;
  updatedAt: string;
  firstResponseDueAt: string | null;
  resolutionDueAt: string | null;
  firstRespondedAt: string | null;
  resolvedAt: string | null;
}

export interface CreateTicketPayload {
  title: string;
  description: string;
  categoryId: string;
  priority: TicketPriority;
}

export interface UpdateTicketPayload {
  title?: string;
  description?: string;
  categoryId?: string;
  priority?: TicketPriority;
}
