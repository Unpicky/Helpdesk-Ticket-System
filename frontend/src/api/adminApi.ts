import { http } from '@/api/http';
import type {
  AdminTicketFilter,
  AdminTicketSummary,
  CategorySummary,
  SlaSetting,
  UserSummary
} from '@/types/admin';
import type { TicketPriority } from '@/types/tickets';

export const adminApi = {
  async getUsers(): Promise<UserSummary[]> {
    const { data } = await http.get<UserSummary[]>('/api/admin/users');
    return data;
  },

  async updateUserRole(userId: string, role: UserSummary['role']): Promise<UserSummary> {
    const { data } = await http.put<UserSummary>(`/api/admin/users/${userId}/role`, { role });
    return data;
  },

  async getCategories(): Promise<CategorySummary[]> {
    const { data } = await http.get<CategorySummary[]>('/api/admin/categories');
    return data;
  },

  async createCategory(name: string): Promise<CategorySummary> {
    const { data } = await http.post<CategorySummary>('/api/admin/categories', { name });
    return data;
  },

  async updateCategory(categoryId: string, name: string): Promise<CategorySummary> {
    const { data } = await http.put<CategorySummary>(`/api/admin/categories/${categoryId}`, { name });
    return data;
  },

  async deleteCategory(categoryId: string): Promise<void> {
    await http.delete(`/api/admin/categories/${categoryId}`);
  },

  async getTickets(filter: AdminTicketFilter = {}): Promise<AdminTicketSummary[]> {
    const { data } = await http.get<AdminTicketSummary[]>('/api/admin/tickets', {
      params: filter
    });

    return data;
  },

  async getSlaSettings(): Promise<SlaSetting[]> {
    const { data } = await http.get<SlaSetting[]>('/api/admin/sla-settings');
    return data;
  },

  async updateSlaSetting(priority: TicketPriority, firstResponseTargetMinutes: number, resolutionTargetMinutes: number): Promise<SlaSetting> {
    const { data } = await http.put<SlaSetting>(`/api/admin/sla-settings/${priority}`, {
      firstResponseTargetMinutes,
      resolutionTargetMinutes
    });

    return data;
  }
};
