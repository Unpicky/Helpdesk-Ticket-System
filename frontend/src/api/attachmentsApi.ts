import { http } from '@/api/http';
import type { AttachmentItem } from '@/types/attachments';

function parseFileName(contentDisposition: string | undefined, fallback: string): string {
  if (!contentDisposition) {
    return fallback;
  }

  const match = contentDisposition.match(/filename\*?=(?:UTF-8''|\")?([^\";]+)/i);

  if (!match?.[1]) {
    return fallback;
  }

  return decodeURIComponent(match[1].replace(/\"/g, ''));
}

export const attachmentsApi = {
  async list(ticketId: string): Promise<AttachmentItem[]> {
    const { data } = await http.get<AttachmentItem[]>(`/api/tickets/${ticketId}/attachments`);
    return data;
  },

  async upload(ticketId: string, file: File): Promise<AttachmentItem> {
    const formData = new FormData();
    formData.append('file', file);

    const { data } = await http.post<AttachmentItem>(`/api/tickets/${ticketId}/attachments`, formData, {
      headers: {
        'Content-Type': 'multipart/form-data'
      }
    });

    return data;
  },

  async download(ticketId: string, attachmentId: string, fallbackName: string): Promise<void> {
    const response = await http.get<Blob>(`/api/tickets/${ticketId}/attachments/${attachmentId}`, {
      responseType: 'blob'
    });

    const blobUrl = URL.createObjectURL(response.data);
    const link = document.createElement('a');
    const contentDisposition = response.headers['content-disposition'];

    link.href = blobUrl;
    link.download = parseFileName(contentDisposition, fallbackName);
    document.body.appendChild(link);
    link.click();
    link.remove();

    URL.revokeObjectURL(blobUrl);
  },

  async remove(ticketId: string, attachmentId: string): Promise<void> {
    await http.delete(`/api/tickets/${ticketId}/attachments/${attachmentId}`);
  }
};
