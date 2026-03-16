import { useNavigate } from 'react-router-dom';
import { STATUS_LABELS } from '@/constants/tickets';
import type { TicketSummary } from '@/types/tickets';
import { formatDateTime, isOverdue } from '@/utils/format';

interface TicketTableProps {
  title: string;
  tickets: TicketSummary[];
  emptyText: string;
}

export function TicketTable({ title, tickets, emptyText }: TicketTableProps) {
  const navigate = useNavigate();

  return (
    <section className="panel">
      <h2 className="panel__title">{title}</h2>
      {tickets.length === 0 ? (
        <p className="empty-line">{emptyText}</p>
      ) : (
        <div className="table-wrap">
          <table className="table">
            <thead>
              <tr>
                <th>Title</th>
                <th>Status</th>
                <th>Priority</th>
                <th>Category</th>
                <th>Due</th>
                <th>Updated</th>
              </tr>
            </thead>
            <tbody>
              {tickets.map((ticket) => (
                <tr
                  key={ticket.id}
                  className="row-link"
                  onClick={() => navigate(`/tickets/${ticket.id}`)}
                >
                  <td>{ticket.title}</td>
                  <td>{STATUS_LABELS[ticket.status]}</td>
                  <td>{ticket.priority}</td>
                  <td>{ticket.categoryName}</td>
                  <td className={isOverdue(ticket.resolutionDueAt) ? 'text-danger' : ''}>
                    {formatDateTime(ticket.resolutionDueAt)}
                  </td>
                  <td>{formatDateTime(ticket.updatedAt)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  );
}
