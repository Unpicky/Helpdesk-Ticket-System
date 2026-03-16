import { FormEvent, useEffect, useMemo, useState } from 'react';
import { adminApi } from '@/api/adminApi';
import { toApiError } from '@/api/http';
import { ErrorBlock, LoadingBlock } from '@/components/Feedback';
import { TICKET_PRIORITIES, TICKET_STATUSES } from '@/constants/tickets';
import type { CategorySummary, SlaSetting, UserSummary } from '@/types/admin';
import type { TicketPriority, TicketStatus, TicketSummary } from '@/types/tickets';
import { formatDateTime, isOverdue } from '@/utils/format';

export function AdminPage() {
  const [users, setUsers] = useState<UserSummary[]>([]);
  const [categories, setCategories] = useState<CategorySummary[]>([]);
  const [tickets, setTickets] = useState<TicketSummary[]>([]);
  const [slaSettings, setSlaSettings] = useState<SlaSetting[]>([]);

  const [newCategoryName, setNewCategoryName] = useState('');
  const [categoryDraft, setCategoryDraft] = useState<Record<string, string>>({});
  const [slaDraft, setSlaDraft] = useState<Record<string, { first: number; resolution: number }>>({});

  const [statusFilter, setStatusFilter] = useState<TicketStatus | ''>('');
  const [priorityFilter, setPriorityFilter] = useState<TicketPriority | ''>('');
  const [overdueOnly, setOverdueOnly] = useState(false);

  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    void loadAll();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  useEffect(() => {
    setSlaDraft((prev) => {
      const next = { ...prev };

      for (const item of slaSettings) {
        next[item.priority] ??= {
          first: item.firstResponseTargetMinutes,
          resolution: item.resolutionTargetMinutes
        };
      }

      return next;
    });
  }, [slaSettings]);

  async function loadAll() {
    setLoading(true);
    setError('');

    try {
      const [usersData, categoriesData, ticketsData, slaData] = await Promise.all([
        adminApi.getUsers(),
        adminApi.getCategories(),
        adminApi.getTickets({}),
        adminApi.getSlaSettings()
      ]);

      setUsers(usersData);
      setCategories(categoriesData);
      setTickets(ticketsData);
      setSlaSettings(slaData);
      setCategoryDraft(
        categoriesData.reduce<Record<string, string>>((acc, item) => {
          acc[item.id] = item.name;
          return acc;
        }, {})
      );
    } catch (err) {
      setError(toApiError(err));
    } finally {
      setLoading(false);
    }
  }

  async function refreshTickets() {
    try {
      const data = await adminApi.getTickets({
        status: statusFilter || undefined,
        priority: priorityFilter || undefined,
        overdueOnly
      });

      setTickets(data);
    } catch (err) {
      setError(toApiError(err));
    }
  }

  async function onUpdateRole(userId: string, role: UserSummary['role']) {
    setBusy(true);
    setError('');

    try {
      const updated = await adminApi.updateUserRole(userId, role);
      setUsers((prev) => prev.map((user) => (user.id === userId ? updated : user)));
    } catch (err) {
      setError(toApiError(err));
    } finally {
      setBusy(false);
    }
  }

  async function onCreateCategory(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (!newCategoryName.trim()) {
      return;
    }

    setBusy(true);
    setError('');

    try {
      const created = await adminApi.createCategory(newCategoryName.trim());
      setCategories((prev) => [...prev, created].sort((a, b) => a.name.localeCompare(b.name)));
      setCategoryDraft((prev) => ({ ...prev, [created.id]: created.name }));
      setNewCategoryName('');
    } catch (err) {
      setError(toApiError(err));
    } finally {
      setBusy(false);
    }
  }

  async function onSaveCategory(categoryId: string) {
    const name = categoryDraft[categoryId]?.trim();

    if (!name) {
      return;
    }

    setBusy(true);
    setError('');

    try {
      const updated = await adminApi.updateCategory(categoryId, name);
      setCategories((prev) => prev.map((item) => (item.id === categoryId ? updated : item)));
      setCategoryDraft((prev) => ({ ...prev, [categoryId]: updated.name }));
    } catch (err) {
      setError(toApiError(err));
    } finally {
      setBusy(false);
    }
  }

  async function onDeleteCategory(categoryId: string) {
    if (!window.confirm('Delete this category?')) {
      return;
    }

    setBusy(true);
    setError('');

    try {
      await adminApi.deleteCategory(categoryId);
      setCategories((prev) => prev.filter((item) => item.id !== categoryId));
      setCategoryDraft((prev) => {
        const next = { ...prev };
        delete next[categoryId];
        return next;
      });
    } catch (err) {
      setError(toApiError(err));
    } finally {
      setBusy(false);
    }
  }

  async function onSaveSla(priority: TicketPriority) {
    const draft = slaDraft[priority];

    if (!draft) {
      return;
    }

    setBusy(true);
    setError('');

    try {
      const updated = await adminApi.updateSlaSetting(priority, draft.first, draft.resolution);
      setSlaSettings((prev) => prev.map((item) => (item.priority === priority ? updated : item)));
    } catch (err) {
      setError(toApiError(err));
    } finally {
      setBusy(false);
    }
  }

  const overdueCount = useMemo(
    () => tickets.filter((ticket) => isOverdue(ticket.resolutionDueAt) && ticket.status !== 'Resolved' && ticket.status !== 'Closed').length,
    [tickets]
  );

  if (loading) {
    return <LoadingBlock label="Loading admin panel..." />;
  }

  return (
    <div className="page-stack">
      <section className="panel">
        <h1>Admin Panel</h1>
        <p className="muted">Manage users, categories, SLA and full ticket queue.</p>
        {error && <div className="inline-error">{error}</div>}
      </section>

      <section className="panel">
        <h2 className="panel__title">Users</h2>
        <div className="table-wrap">
          <table className="table">
            <thead>
              <tr>
                <th>Email</th>
                <th>Role</th>
                <th>Created</th>
              </tr>
            </thead>
            <tbody>
              {users.map((user) => (
                <tr key={user.id}>
                  <td>{user.email}</td>
                  <td>
                    <select
                      value={user.role}
                      disabled={busy}
                      onChange={(e) => void onUpdateRole(user.id, e.target.value as UserSummary['role'])}
                    >
                      <option value="Requester">Requester</option>
                      <option value="Agent">Agent</option>
                      <option value="Admin">Admin</option>
                    </select>
                  </td>
                  <td>{formatDateTime(user.createdAt)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>

      <section className="panel">
        <h2 className="panel__title">Categories</h2>
        <form className="row-inline" onSubmit={onCreateCategory}>
          <input
            value={newCategoryName}
            onChange={(e) => setNewCategoryName(e.target.value)}
            placeholder="New category"
            required
          />
          <button className="button" disabled={busy} type="submit">
            Add
          </button>
        </form>
        <ul className="list">
          {categories.map((item) => (
            <li key={item.id} className="list__item">
              <input
                value={categoryDraft[item.id] ?? ''}
                onChange={(e) =>
                  setCategoryDraft((prev) => ({
                    ...prev,
                    [item.id]: e.target.value
                  }))
                }
              />
              <div className="list__actions">
                <button type="button" className="button button--ghost" onClick={() => void onSaveCategory(item.id)}>
                  Save
                </button>
                <button type="button" className="button button--danger" onClick={() => void onDeleteCategory(item.id)}>
                  Delete
                </button>
              </div>
            </li>
          ))}
        </ul>
      </section>

      <section className="panel">
        <h2 className="panel__title">SLA Settings</h2>
        <div className="table-wrap">
          <table className="table">
            <thead>
              <tr>
                <th>Priority</th>
                <th>First Response (min)</th>
                <th>Resolution (min)</th>
                <th>Updated</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {slaSettings.map((item) => (
                <tr key={item.id}>
                  <td>{item.priority}</td>
                  <td>
                    <input
                      type="number"
                      min={1}
                      value={slaDraft[item.priority]?.first ?? item.firstResponseTargetMinutes}
                      onChange={(e) =>
                        setSlaDraft((prev) => ({
                          ...prev,
                          [item.priority]: {
                            first: Number(e.target.value),
                            resolution: prev[item.priority]?.resolution ?? item.resolutionTargetMinutes
                          }
                        }))
                      }
                    />
                  </td>
                  <td>
                    <input
                      type="number"
                      min={1}
                      value={slaDraft[item.priority]?.resolution ?? item.resolutionTargetMinutes}
                      onChange={(e) =>
                        setSlaDraft((prev) => ({
                          ...prev,
                          [item.priority]: {
                            first: prev[item.priority]?.first ?? item.firstResponseTargetMinutes,
                            resolution: Number(e.target.value)
                          }
                        }))
                      }
                    />
                  </td>
                  <td>{formatDateTime(item.updatedAt)}</td>
                  <td>
                    <button className="button button--ghost" onClick={() => void onSaveSla(item.priority)}>
                      Save
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>

      <section className="panel">
        <div className="panel__head">
          <h2 className="panel__title">All Tickets</h2>
          <span className="chip chip--active">Overdue: {overdueCount}</span>
        </div>

        <div className="filters">
          <label className="field">
            <span>Status</span>
            <select value={statusFilter} onChange={(e) => setStatusFilter(e.target.value as TicketStatus | '')}>
              <option value="">All</option>
              {TICKET_STATUSES.map((item) => (
                <option key={item} value={item}>{item}</option>
              ))}
            </select>
          </label>

          <label className="field">
            <span>Priority</span>
            <select value={priorityFilter} onChange={(e) => setPriorityFilter(e.target.value as TicketPriority | '')}>
              <option value="">All</option>
              {TICKET_PRIORITIES.map((item) => (
                <option key={item} value={item}>{item}</option>
              ))}
            </select>
          </label>

          <label className="field field--checkbox">
            <input type="checkbox" checked={overdueOnly} onChange={(e) => setOverdueOnly(e.target.checked)} />
            <span>Only overdue</span>
          </label>

          <button type="button" className="button" onClick={() => void refreshTickets()}>
            Apply Filters
          </button>
        </div>

        <div className="table-wrap">
          <table className="table">
            <thead>
              <tr>
                <th>Title</th>
                <th>Status</th>
                <th>Priority</th>
                <th>Category</th>
                <th>Requester</th>
                <th>Assigned</th>
                <th>Due</th>
              </tr>
            </thead>
            <tbody>
              {tickets.map((ticket) => (
                <tr key={ticket.id}>
                  <td>{ticket.title}</td>
                  <td>{ticket.status}</td>
                  <td>{ticket.priority}</td>
                  <td>{ticket.categoryName}</td>
                  <td>{ticket.requesterId}</td>
                  <td>{ticket.assignedAgentId ?? '-'}</td>
                  <td className={isOverdue(ticket.resolutionDueAt) ? 'text-danger' : ''}>
                    {formatDateTime(ticket.resolutionDueAt)}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>

      {error && <ErrorBlock message={error} />}
    </div>
  );
}
