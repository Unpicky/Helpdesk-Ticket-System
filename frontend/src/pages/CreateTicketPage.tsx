import { ChangeEvent, FormEvent, useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { aiApi } from '@/api/aiApi';
import { attachmentsApi } from '@/api/attachmentsApi';
import { toApiError } from '@/api/http';
import { ticketsApi } from '@/api/ticketsApi';
import { ErrorBlock, LoadingBlock } from '@/components/Feedback';
import { TICKET_PRIORITIES } from '@/constants/tickets';
import type { TicketCategory, TicketPriority } from '@/types/tickets';

export function CreateTicketPage() {
  const navigate = useNavigate();

  const [categories, setCategories] = useState<TicketCategory[]>([]);
  const [title, setTitle] = useState('');
  const [description, setDescription] = useState('');
  const [categoryId, setCategoryId] = useState('');
  const [priority, setPriority] = useState<TicketPriority>('Medium');
  const [files, setFiles] = useState<File[]>([]);

  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [aiBusy, setAiBusy] = useState(false);
  const [aiMessage, setAiMessage] = useState('');
  const [aiTags, setAiTags] = useState<string[]>([]);
  const [aiConfidence, setAiConfidence] = useState<number | null>(null);

  useEffect(() => {
    let mounted = true;

    async function run() {
      try {
        const items = await ticketsApi.getCategories();

        if (mounted) {
          setCategories(items);
          setCategoryId(items[0]?.id ?? '');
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
  }, []);

  async function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError('');
    setBusy(true);

    try {
      const created = await ticketsApi.create({
        title,
        description,
        categoryId,
        priority
      });

      if (files.length > 0) {
        const uploadResults = await Promise.allSettled(files.map((file) => attachmentsApi.upload(created.id, file)));
        const failedFiles = uploadResults
          .map((result, index) => ({ result, fileName: files[index]?.name ?? `File #${index + 1}` }))
          .filter((item) => item.result.status === 'rejected')
          .map((item) => item.fileName);

        if (failedFiles.length > 0) {
          window.alert(
            `Ticket created, but some attachments failed: ${failedFiles.join(', ')}. You can retry upload on the ticket page.`
          );
        }
      }

      navigate(`/tickets/${created.id}`);
    } catch (err) {
      setError(toApiError(err));
    } finally {
      setBusy(false);
    }
  }

  function pickFiles(event: ChangeEvent<HTMLInputElement>) {
    const nextFiles = Array.from(event.target.files ?? []);

    if (nextFiles.length > 0) {
      setFiles((prev) => [...prev, ...nextFiles]);
    }

    event.currentTarget.value = '';
  }

  function removeSelectedFile(index: number) {
    setFiles((prev) => prev.filter((_, fileIndex) => fileIndex !== index));
  }

  async function suggestWithAi() {
    const cleanTitle = title.trim();
    const cleanDescription = description.trim();

    if (!cleanTitle || !cleanDescription) {
      setAiMessage('Fill title and description before running AI suggestion.');
      return;
    }

    setAiBusy(true);
    setAiMessage('');

    try {
      const suggestion = await aiApi.classify(cleanTitle, cleanDescription);
      setAiTags(suggestion.tags);
      setAiConfidence(suggestion.confidence);

      if (!suggestion.available) {
        setAiMessage(suggestion.message ?? 'AI service is unavailable.');
        return;
      }

      if (suggestion.priority) {
        setPriority(suggestion.priority);
      }

      if (suggestion.category) {
        const matchedCategory = categories.find(
          (item) => item.name.toLowerCase() === suggestion.category?.toLowerCase()
        );

        if (matchedCategory) {
          setCategoryId(matchedCategory.id);
        }
      }

      setAiMessage(suggestion.message ?? 'AI suggestion applied.');
    } catch (err) {
      setAiMessage(toApiError(err));
    } finally {
      setAiBusy(false);
    }
  }

  if (loading) {
    return <LoadingBlock label="Loading categories..." />;
  }

  if (error && categories.length === 0) {
    return <ErrorBlock message={error} />;
  }

  return (
    <section className="panel panel--narrow">
      <h1>Create Ticket</h1>
      <form className="form-grid" onSubmit={onSubmit}>
        <label className="field">
          <span>Title</span>
          <input
            value={title}
            onChange={(e) => setTitle(e.target.value)}
            required
            maxLength={200}
            placeholder="Short summary"
          />
        </label>

        <label className="field">
          <span>Description</span>
          <textarea
            value={description}
            onChange={(e) => setDescription(e.target.value)}
            required
            rows={8}
            maxLength={4000}
            placeholder="Describe the issue"
          />
        </label>

        <div className="field">
          <span>Attachments (optional)</span>
          <div className="attachments-head">
            <label className="button button--ghost file-trigger">
              Select Files
              <input type="file" multiple onChange={pickFiles} disabled={busy} />
            </label>
          </div>
          {files.length > 0 ? (
            <ul className="list">
              {files.map((file, index) => (
                <li key={`${file.name}-${file.size}-${index}`} className="list__item">
                  <span>{file.name}</span>
                  <div className="list__actions">
                    <button
                      type="button"
                      className="button button--ghost"
                      onClick={() => removeSelectedFile(index)}
                      disabled={busy}
                    >
                      Remove
                    </button>
                  </div>
                </li>
              ))}
            </ul>
          ) : (
            <p className="empty-line">No files selected.</p>
          )}
        </div>

        <div className="ai-tools-row">
          <button type="button" className="button button--ghost" onClick={suggestWithAi} disabled={aiBusy || busy}>
            {aiBusy ? 'Analyzing...' : 'Suggest Category & Priority'}
          </button>
          {aiConfidence !== null && <span className="chip">AI confidence: {Math.round(aiConfidence * 100)}%</span>}
        </div>

        {aiTags.length > 0 && <p className="muted">Suggested tags: {aiTags.join(', ')}</p>}
        {aiMessage && <div className="inline-note">{aiMessage}</div>}

        <div className="grid-2">
          <label className="field">
            <span>Category</span>
            <select value={categoryId} onChange={(e) => setCategoryId(e.target.value)} required>
              {categories.map((category) => (
                <option key={category.id} value={category.id}>
                  {category.name}
                </option>
              ))}
            </select>
          </label>

          <label className="field">
            <span>Priority</span>
            <select value={priority} onChange={(e) => setPriority(e.target.value as TicketPriority)}>
              {TICKET_PRIORITIES.map((item) => (
                <option key={item} value={item}>
                  {item}
                </option>
              ))}
            </select>
          </label>
        </div>

        {error && <div className="inline-error">{error}</div>}

        <button type="submit" className="button" disabled={busy || !categoryId}>
          {busy ? (files.length > 0 ? 'Creating & Uploading...' : 'Creating...') : 'Create Ticket'}
        </button>
      </form>
    </section>
  );
}
