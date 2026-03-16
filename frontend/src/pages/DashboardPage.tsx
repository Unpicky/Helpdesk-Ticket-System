import { useEffect, useMemo, useState } from 'react';
import { ticketsApi } from '@/api/ticketsApi';
import { toApiError } from '@/api/http';
import { ErrorBlock, LoadingBlock } from '@/components/Feedback';
import { StatCard } from '@/components/StatCard';
import { TicketTable } from '@/components/TicketTable';
import { TICKET_PRIORITIES, TICKET_STATUSES } from '@/constants/tickets';
import { useAuth } from '@/auth/AuthContext';
import type { TicketPriority, TicketStatus, TicketSummary } from '@/types/tickets';
import { isOverdue } from '@/utils/format';

export function DashboardPage() {
  const { session } = useAuth();

  const [tickets, setTickets] = useState<TicketSummary[]>([]);
  const [status, setStatus] = useState<TicketStatus | ''>('');
  const [priority, setPriority] = useState<TicketPriority | ''>('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    let mounted = true;

    async function run() {
      setLoading(true);
      setError('');

      try {
        const data = await ticketsApi.list({
          status: status || undefined,
          priority: priority || undefined
        });

        if (mounted) {
          setTickets(data);
        }
      } catch (err) {
        if (mounted) {
          setError(toApiError(err));
        }
      } finally {
        if (mounted) {
          setLoading(false);
        }
      }
    }

    run();

    return () => {
      mounted = false;
    };
  }, [status, priority]);

  const myTickets = useMemo(() => {
    if (!session) {
      return [];
    }

    if (session.role === 'Requester') {
      return tickets;
    }

    return tickets.filter((x) => x.requesterId === session.userId);
  }, [tickets, session]);

  const assignedTickets = useMemo(() => {
    if (!session) {
      return [];
    }

    return tickets.filter((x) => x.assignedAgentId === session.userId);
  }, [tickets, session]);

  const overdueTickets = useMemo(
    () => tickets.filter((x) => isOverdue(x.resolutionDueAt) && x.status !== 'Resolved' && x.status !== 'Closed'),
    [tickets]
  );

  if (loading) {
    return <LoadingBlock label="Loading dashboard..." />;
  }

  if (error) {
    return <ErrorBlock message={error} />;
  }

  return (
    <div className="page-stack">
      <section className="panel">
        <h1>Ticket Dashboard</h1>
        <div className="filters">
          <label className="field">
            <span>Status</span>
            <select value={status} onChange={(e) => setStatus(e.target.value as TicketStatus | '')}>
              <option value="">All</option>
              {TICKET_STATUSES.map((item) => (
                <option key={item} value={item}>
                  {item}
                </option>
              ))}
            </select>
          </label>
          <label className="field">
            <span>Priority</span>
            <select value={priority} onChange={(e) => setPriority(e.target.value as TicketPriority | '')}>
              <option value="">All</option>
              {TICKET_PRIORITIES.map((item) => (
                <option key={item} value={item}>
                  {item}
                </option>
              ))}
            </select>
          </label>
        </div>
        <div className="stat-grid">
          <StatCard title="Visible Tickets" value={tickets.length} />
          <StatCard title="My Tickets" value={myTickets.length} />
          <StatCard title="Assigned To Me" value={assignedTickets.length} tone="warn" />
          <StatCard title="Overdue" value={overdueTickets.length} tone="danger" />
        </div>
      </section>

      <TicketTable title="My Tickets" tickets={myTickets} emptyText="No tickets in this group." />
      <TicketTable title="Assigned Tickets" tickets={assignedTickets} emptyText="No assigned tickets." />
      <TicketTable title="Overdue Tickets" tickets={overdueTickets} emptyText="No overdue tickets." />
    </div>
  );
}
