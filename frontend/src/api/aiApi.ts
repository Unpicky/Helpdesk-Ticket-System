import { http } from '@/api/http';
import type { AiClassification, AiDraftReply, AiThreadSummary } from '@/types/ai';

export const aiApi = {
  async classify(title: string, description: string): Promise<AiClassification> {
    const { data } = await http.post<AiClassification>('/api/ai/classify', {
      title,
      description
    });

    return data;
  },

  async draftReply(ticketId: string): Promise<AiDraftReply> {
    const { data } = await http.post<AiDraftReply>(`/api/ai/tickets/${ticketId}/draft-reply`);
    return data;
  },

  async summarize(ticketId: string): Promise<AiThreadSummary> {
    const { data } = await http.post<AiThreadSummary>(`/api/ai/tickets/${ticketId}/summarize`);
    return data;
  }
};
