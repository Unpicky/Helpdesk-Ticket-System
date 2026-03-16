import { http } from '@/api/http';
import type {
  CreateTicketPayload,
  TicketCategory,
  TicketDetails,
  TicketPriority,
  TicketStatus,
  TicketSummary,
  UpdateTicketPayload
} from '@/types/tickets';

export interface TicketListParams {
  status?: TicketStatus;
  priority?: TicketPriority;
  overdueOnly?: boolean;
}

export const ticketsApi = {
  async getCategories(): Promise<TicketCategory[]> {
    const { data } = await http.get<TicketCategory[]>('/api/tickets/categories');
    return data;
  },

  async list(params: TicketListParams = {}): Promise<TicketSummary[]> {
    const { data } = await http.get<TicketSummary[]>('/api/tickets', { params });
    return data;
  },

  async getById(ticketId: string): Promise<TicketDetails> {
    const { data } = await http.get<TicketDetails>(`/api/tickets/${ticketId}`);
    return data;
  },

  async create(payload: CreateTicketPayload): Promise<TicketDetails> {
    const { data } = await http.post<TicketDetails>('/api/tickets', payload);
    return data;
  },

  async update(ticketId: string, payload: UpdateTicketPayload): Promise<TicketDetails> {
    const { data } = await http.put<TicketDetails>(`/api/tickets/${ticketId}`, payload);
    return data;
  },

  async assign(ticketId: string, assignedAgentId: string | null): Promise<TicketDetails> {
    const { data } = await http.put<TicketDetails>(`/api/tickets/${ticketId}/assign`, {
      assignedAgentId
    });

    return data;
  },

  async changeStatus(ticketId: string, status: TicketStatus): Promise<TicketDetails> {
    const { data } = await http.put<TicketDetails>(`/api/tickets/${ticketId}/status`, {
      status
    });

    return data;
  },

  async remove(ticketId: string): Promise<void> {
    await http.delete(`/api/tickets/${ticketId}`);
  }
};
