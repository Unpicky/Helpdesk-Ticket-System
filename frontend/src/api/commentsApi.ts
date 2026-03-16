import { http } from '@/api/http';
import type { CommentItem } from '@/types/comments';

export const commentsApi = {
  async list(ticketId: string): Promise<CommentItem[]> {
    const { data } = await http.get<CommentItem[]>(`/api/tickets/${ticketId}/comments`);
    return data;
  },

  async add(ticketId: string, message: string): Promise<CommentItem> {
    const { data } = await http.post<CommentItem>(`/api/tickets/${ticketId}/comments`, {
      message
    });

    return data;
  }
};
