import type { TicketPriority, TicketStatus } from '@/types/tickets';

export const TICKET_STATUSES: TicketStatus[] = [
  'New',
  'InProgress',
  'Resolved',
  'Closed'
];

export const TICKET_PRIORITIES: TicketPriority[] = [
  'Low',
  'Medium',
  'High',
  'Critical'
];

export const STATUS_LABELS: Record<TicketStatus, string> = {
  New: 'New',
  InProgress: 'In Progress',
  Resolved: 'Resolved',
  Closed: 'Closed'
};
