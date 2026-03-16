import { FormEvent, useCallback, useEffect, useMemo, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { aiApi } from '@/api/aiApi';
import { attachmentsApi } from '@/api/attachmentsApi';
import { commentsApi } from '@/api/commentsApi';
import { toApiError } from '@/api/http';
import { ticketsApi } from '@/api/ticketsApi';
import { useAuth } from '@/auth/AuthContext';
import { ErrorBlock, LoadingBlock } from '@/components/Feedback';
import { TICKET_PRIORITIES, TICKET_STATUSES } from '@/constants/tickets';
import type { AttachmentItem } from '@/types/attachments';
import type { CommentItem } from '@/types/comments';
import type { TicketCategory, TicketDetails, TicketPriority, TicketStatus } from '@/types/tickets';
import { formatDateTime, isOverdue } from '@/utils/format';

export function TicketDetailsPage() {
  const { ticketId = '' } = useParams();
  const navigate = useNavigate();
  const { session } = useAuth();

  const [ticket, setTicket] = useState<TicketDetails | null>(null);
  const [comments, setComments] = useState<CommentItem[]>([]);
  const [attachments, setAttachments] = useState<AttachmentItem[]>([]);
  const [categories, setCategories] = useState<TicketCategory[]>([]);

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);

  const [commentMessage, setCommentMessage] = useState('');
  const [statusInput, setStatusInput] = useState<TicketStatus>('New');
  const [editTitle, setEditTitle] = useState('');
  const [editDescription, setEditDescription] = useState('');
  const [editCategoryId, setEditCategoryId] = useState('');
  const [editPriority, setEditPriority] = useState<TicketPriority>('Medium');
  const [aiBusy, setAiBusy] = useState(false);
  const [aiInfo, setAiInfo] = useState('');
  const [aiSummary, setAiSummary] = useState('');
  const [aiDraft, setAiDraft] = useState('');
  const [aiConfidence, setAiConfidence] = useState<number | null>(null);

  const syncFormFromTicket = useCallback((item: TicketDetails) => {
    setStatusInput(item.status);
    setEditTitle(item.title);
    setEditDescription(item.description);
    setEditCategoryId(item.categoryId);
    setEditPriority(item.priority);
  }, []);

  const loadEverything = useCallback(async () => {
    if (!ticketId) {
      return;
    }

    setLoading(true);
    setError('');

    try {
      const [ticketData, commentsData, attachmentsData, categoriesData] = await Promise.all([
        ticketsApi.getById(ticketId),
        commentsApi.list(ticketId),
        attachmentsApi.list(ticketId),
        ticketsApi.getCategories()
      ]);

      setTicket(ticketData);
      setComments(commentsData);
      setAttachments(attachmentsData);
      setCategories(categoriesData);
      syncFormFromTicket(ticketData);
    } catch (err) {
      setError(toApiError(err));
    } finally {
      setLoading(false);
    }
  }, [ticketId, syncFormFromTicket]);

  useEffect(() => {
    void loadEverything();
  }, [loadEverything]);

  const canAssign = session?.role === 'Agent' || session?.role === 'Admin';
  const canEdit = useMemo(() => {
    if (!session || !ticket) {
      return false;
    }

    if (session.role === 'Admin' || session.role === 'Agent') {
      return true;
    }

    return session.role === 'Requester' && session.userId === ticket.requesterId && ticket.status === 'New';
  }, [session, ticket]);

  const canDelete = useMemo(() => {
    if (!session || !ticket) {
      return false;
    }

    if (session.role === 'Admin') {
      return true;
    }

    return session.role === 'Requester' && session.userId === ticket.requesterId && ticket.status === 'New';
  }, [session, ticket]);

  const canChangeStatus = useMemo(() => {
    if (!session || !ticket) {
      return false;
    }

    if (session.role === 'Agent' || session.role === 'Admin') {
      return true;
    }

    return session.role === 'Requester' && session.userId === ticket.requesterId && ticket.status === 'Resolved';
  }, [session, ticket]);

  async function submitComment(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (!commentMessage.trim()) {
      return;
    }

    setBusy(true);
    setError('');

    try {
      await commentsApi.add(ticketId, commentMessage.trim());
      setCommentMessage('');
      const next = await commentsApi.list(ticketId);
      setComments(next);
    } catch (err) {
      setError(toApiError(err));
    } finally {
      setBusy(false);
    }
  }

  async function submitStatus(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (!ticket) {
      return;
    }

    setBusy(true);
    setError('');

    try {
      const updated = await ticketsApi.changeStatus(ticket.id, statusInput);
      setTicket(updated);
      syncFormFromTicket(updated);
    } catch (err) {
      setError(toApiError(err));
    } finally {
      setBusy(false);
    }
  }

  async function assignToMe() {
    if (!ticket || !session) {
      return;
    }

    setBusy(true);
    setError('');

    try {
      const updated = await ticketsApi.assign(ticket.id, session.userId);
      setTicket(updated);
    } catch (err) {
      setError(toApiError(err));
    } finally {
      setBusy(false);
    }
  }

  async function unassign() {
    if (!ticket) {
      return;
    }

    setBusy(true);
    setError('');

    try {
      const updated = await ticketsApi.assign(ticket.id, null);
      setTicket(updated);
    } catch (err) {
      setError(toApiError(err));
    } finally {
      setBusy(false);
    }
  }

  async function submitEdit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (!ticket) {
      return;
    }

    setBusy(true);
    setError('');

    try {
      const updated = await ticketsApi.update(ticket.id, {
        title: editTitle,
        description: editDescription,
        categoryId: editCategoryId,
        priority: editPriority
      });

      setTicket(updated);
      syncFormFromTicket(updated);
    } catch (err) {
      setError(toApiError(err));
    } finally {
      setBusy(false);
    }
  }

  async function uploadAttachment(file: File) {
    setBusy(true);
    setError('');

    try {
      await attachmentsApi.upload(ticketId, file);
      const next = await attachmentsApi.list(ticketId);
      setAttachments(next);
    } catch (err) {
      setError(toApiError(err));
    } finally {
      setBusy(false);
    }
  }

  async function removeAttachment(attachmentId: string) {
    setBusy(true);
    setError('');

    try {
      await attachmentsApi.remove(ticketId, attachmentId);
      setAttachments((prev) => prev.filter((item) => item.id !== attachmentId));
    } catch (err) {
      setError(toApiError(err));
    } finally {
      setBusy(false);
    }
  }

  async function deleteTicket() {
    if (!ticket || !window.confirm('Delete this ticket?')) {
      return;
    }

    setBusy(true);
    setError('');

    try {
      await ticketsApi.remove(ticket.id);
      navigate('/dashboard');
    } catch (err) {
      setError(toApiError(err));
      setBusy(false);
    }
  }

  async function summarizeThread() {
    if (!ticketId) {
      return;
    }

    setAiBusy(true);
    setAiInfo('');

    try {
      const result = await aiApi.summarize(ticketId);

      if (!result.available) {
        setAiInfo(result.message ?? 'AI service is unavailable.');
        return;
      }

      setAiSummary(result.summary ?? '');
      setAiInfo(result.message ?? 'Summary generated.');
    } catch (err) {
      setAiInfo(toApiError(err));
    } finally {
      setAiBusy(false);
    }
  }

  async function draftReply() {
    if (!ticketId) {
      return;
    }

    setAiBusy(true);
    setAiInfo('');

    try {
      const result = await aiApi.draftReply(ticketId);

      if (!result.available) {
        setAiInfo(result.message ?? 'AI service is unavailable.');
        return;
      }

      setAiDraft(result.draft ?? '');
      setAiConfidence(result.confidence ?? null);
      setAiInfo(result.message ?? 'Draft reply generated.');
    } catch (err) {
      setAiInfo(toApiError(err));
    } finally {
      setAiBusy(false);
    }
  }

  if (loading) {
    return <LoadingBlock label="Loading ticket..." />;
  }

  if (error && !ticket) {
    return <ErrorBlock message={error} />;
  }

  if (!ticket) {
    return <ErrorBlock message="Ticket not found." />;
  }

  return (
    <div className="page-stack">
      <section className="panel">
        <div className="panel__head">
          <h1>{ticket.title}</h1>
          {canDelete && (
            <button type="button" className="button button--danger" onClick={deleteTicket} disabled={busy}>
              Delete Ticket
            </button>
          )}
        </div>

        <div className="kv-grid">
          <div><span>Status</span><strong>{ticket.status}</strong></div>
          <div><span>Priority</span><strong>{ticket.priority}</strong></div>
          <div><span>Category</span><strong>{ticket.categoryName}</strong></div>
          <div><span>Requester</span><strong>{ticket.requesterId}</strong></div>
          <div><span>Assigned Agent</span><strong>{ticket.assignedAgentId ?? '-'}</strong></div>
          <div>
            <span>Resolution Due</span>
            <strong className={isOverdue(ticket.resolutionDueAt) ? 'text-danger' : ''}>{formatDateTime(ticket.resolutionDueAt)}</strong>
          </div>
          <div><span>Created</span><strong>{formatDateTime(ticket.createdAt)}</strong></div>
          <div><span>Updated</span><strong>{formatDateTime(ticket.updatedAt)}</strong></div>
        </div>

        <p className="ticket-description">{ticket.description}</p>
      </section>

      {error && <ErrorBlock message={error} />}

      <section className="panel">
        <h2 className="panel__title">Ticket Actions</h2>
        <div className="grid-2">
          {canEdit && (
            <form className="form-grid" onSubmit={submitEdit}>
              <h3>Edit Ticket</h3>
              <label className="field">
                <span>Title</span>
                <input value={editTitle} onChange={(e) => setEditTitle(e.target.value)} required />
              </label>
              <label className="field">
                <span>Description</span>
                <textarea value={editDescription} onChange={(e) => setEditDescription(e.target.value)} rows={4} required />
              </label>
              <div className="grid-2">
                <label className="field">
                  <span>Category</span>
                  <select value={editCategoryId} onChange={(e) => setEditCategoryId(e.target.value)}>
                    {categories.map((item) => (
                      <option key={item.id} value={item.id}>
                        {item.name}
                      </option>
                    ))}
                  </select>
                </label>
                <label className="field">
                  <span>Priority</span>
                  <select value={editPriority} onChange={(e) => setEditPriority(e.target.value as TicketPriority)}>
                    {TICKET_PRIORITIES.map((item) => (
                      <option key={item} value={item}>
                        {item}
                      </option>
                    ))}
                  </select>
                </label>
              </div>
              <button type="submit" className="button" disabled={busy}>Save Changes</button>
            </form>
          )}

          <div className="stack-gap">
            {canChangeStatus && (
              <form className="form-grid" onSubmit={submitStatus}>
                <h3>Change Status</h3>
                <label className="field">
                  <span>Status</span>
                  <select value={statusInput} onChange={(e) => setStatusInput(e.target.value as TicketStatus)}>
                    {TICKET_STATUSES.map((item) => (
                      <option key={item} value={item}>
                        {item}
                      </option>
                    ))}
                  </select>
                </label>
                <button type="submit" className="button" disabled={busy}>Update Status</button>
              </form>
            )}

            {canAssign && (
              <div className="form-grid">
                <h3>Assignment</h3>
                <button type="button" className="button" onClick={assignToMe} disabled={busy}>
                  Assign To Me
                </button>
                <button type="button" className="button button--ghost" onClick={unassign} disabled={busy}>
                  Clear Assignment
                </button>
              </div>
            )}
          </div>
        </div>
      </section>

      <section className="panel">
        <h2 className="panel__title">AI Assistant</h2>
        <div className="ai-tools-row">
          <button type="button" className="button button--ghost" onClick={summarizeThread} disabled={aiBusy || busy}>
            {aiBusy ? 'Please wait...' : 'Summarize Thread'}
          </button>
          <button type="button" className="button button--ghost" onClick={draftReply} disabled={aiBusy || busy}>
            {aiBusy ? 'Please wait...' : 'Draft Reply'}
          </button>
          {aiConfidence !== null && <span className="chip">Draft confidence: {Math.round(aiConfidence * 100)}%</span>}
        </div>

        {aiInfo && <div className="inline-note">{aiInfo}</div>}

        {aiSummary && (
          <article className="ai-output">
            <h3>Thread Summary</h3>
            <p>{aiSummary}</p>
          </article>
        )}

        {aiDraft && (
          <article className="ai-output">
            <div className="panel__head">
              <h3>Draft Reply</h3>
              <button type="button" className="button button--ghost" onClick={() => setCommentMessage(aiDraft)}>
                Use In Comment
              </button>
            </div>
            <p>{aiDraft}</p>
          </article>
        )}
      </section>

      <section className="panel">
        <h2 className="panel__title">Attachments</h2>
        <div className="attachments-head">
          <label className="button button--ghost file-trigger">
            Upload
            <input
              type="file"
              onChange={(event) => {
                const file = event.target.files?.[0];
                if (file) {
                  void uploadAttachment(file);
                  event.currentTarget.value = '';
                }
              }}
            />
          </label>
        </div>
        {attachments.length === 0 ? (
          <p className="empty-line">No attachments.</p>
        ) : (
          <ul className="list">
            {attachments.map((item) => (
              <li key={item.id} className="list__item">
                <span>{item.fileName}</span>
                <div className="list__actions">
                  <button
                    type="button"
                    className="button button--ghost"
                    onClick={() => void attachmentsApi.download(ticketId, item.id, item.fileName)}
                  >
                    Download
                  </button>
                  <button
                    type="button"
                    className="button button--ghost"
                    onClick={() => void removeAttachment(item.id)}
                  >
                    Delete
                  </button>
                </div>
              </li>
            ))}
          </ul>
        )}
      </section>

      <section className="panel">
        <h2 className="panel__title">Comments</h2>
        <form onSubmit={submitComment} className="form-grid">
          <label className="field">
            <span>New Comment</span>
            <textarea
              value={commentMessage}
              onChange={(e) => setCommentMessage(e.target.value)}
              rows={4}
              maxLength={4000}
              required
            />
          </label>
          <button type="submit" className="button" disabled={busy}>
            Add Comment
          </button>
        </form>

        <ul className="comment-list">
          {comments.map((item) => (
            <li key={item.id} className="comment-item">
              <div className="comment-item__head">
                <strong>{item.authorEmail}</strong>
                <span>{item.authorRole}</span>
                <time>{formatDateTime(item.createdAt)}</time>
              </div>
              <p>{item.message}</p>
            </li>
          ))}
        </ul>
      </section>
    </div>
  );
}
