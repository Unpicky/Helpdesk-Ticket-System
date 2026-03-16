import type { TicketPriority } from '@/types/tickets';

export interface AiClassification {
  available: boolean;
  category: string | null;
  priority: TicketPriority | null;
  tags: string[];
  confidence: number | null;
  message: string | null;
}

export interface AiDraftReply {
  available: boolean;
  draft: string | null;
  confidence: number | null;
  message: string | null;
}

export interface AiThreadSummary {
  available: boolean;
  summary: string | null;
  message: string | null;
}
