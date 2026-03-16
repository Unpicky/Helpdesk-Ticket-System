import type { TicketPriority, TicketStatus, TicketSummary } from '@/types/tickets';

export interface UserSummary {
  id: string;
  email: string;
  role: 'Requester' | 'Agent' | 'Admin';
  createdAt: string;
}

export interface CategorySummary {
  id: string;
  name: string;
  createdAt: string;
}

export interface SlaSetting {
  id: string;
  priority: TicketPriority;
  firstResponseTargetMinutes: number;
  resolutionTargetMinutes: number;
  updatedAt: string;
}

export interface AdminTicketFilter {
  status?: TicketStatus;
  priority?: TicketPriority;
  overdueOnly?: boolean;
}

export type AdminTicketSummary = TicketSummary;
