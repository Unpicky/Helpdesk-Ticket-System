import { Link } from 'react-router-dom';

export function NotFoundPage() {
  return (
    <section className="panel panel--narrow">
      <h1>Page not found</h1>
      <p>The page does not exist or you do not have access.</p>
      <Link to="/dashboard" className="button">
        Back to dashboard
      </Link>
    </section>
  );
}
