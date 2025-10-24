import Link from 'next/link';
import { api } from '@/lib/api';

export default async function HomePage() {
  let stats = null;
  
  try {
    stats = await api.getStats();
  } catch (error) {
    console.error('Failed to load stats:', error);
  }

  return (
    <div className="min-h-screen bg-gradient-to-br from-blue-50 to-indigo-100">
      <div className="container mx-auto px-4 py-16">
        <div className="text-center mb-12">
          <h1 className="text-6xl font-bold text-gray-900 mb-4">
            Donation Tracker
          </h1>
          <p className="text-xl text-gray-600">
            Real-time donation tracking powered by event sourcing
          </p>
        </div>

        {stats && (
          <div className="grid grid-cols-2 md:grid-cols-4 gap-6 mb-12">
            <StatCard
              label="Total Donations"
              value={stats.postgres_total}
              color="blue"
            />
            <StatCard
              label="Active"
              value={stats.postgres_active}
              color="green"
            />
            <StatCard
              label="Special"
              value={stats.postgres_special}
              color="yellow"
            />
            <StatCard
              label="Recent (Redis)"
              value={stats.redis_donations}
              color="purple"
            />
          </div>
        )}

        <div className="grid md:grid-cols-2 gap-8 max-w-4xl mx-auto">
          <Link href="/live">
            <div className="p-8 bg-white rounded-xl shadow-lg hover:shadow-xl transition cursor-pointer">
              <div className="text-4xl mb-4">📡</div>
              <h2 className="text-2xl font-bold text-gray-900 mb-2">
                Live Wall
              </h2>
              <p className="text-gray-600">
                Watch donations come in real-time with Server-Sent Events
              </p>
            </div>
          </Link>

          <Link href="/search">
            <div className="p-8 bg-white rounded-xl shadow-lg hover:shadow-xl transition cursor-pointer">
              <div className="text-4xl mb-4">🔍</div>
              <h2 className="text-2xl font-bold text-gray-900 mb-2">
                Search
              </h2>
              <p className="text-gray-600">
                Search and filter donations by name, comment, or dedication
              </p>
            </div>
          </Link>
        </div>
      </div>
    </div>
  );
}

function StatCard({ label, value, color }: { label: string; value: number; color: string }) {
  const colorClasses = {
    blue: 'bg-blue-100 text-blue-800',
    green: 'bg-green-100 text-green-800',
    yellow: 'bg-yellow-100 text-yellow-800',
    purple: 'bg-purple-100 text-purple-800',
  };

  return (
    <div className={`p-6 rounded-lg ${colorClasses[color as keyof typeof colorClasses]}`}>
      <div className="text-3xl font-bold mb-1">{value}</div>
      <div className="text-sm font-medium">{label}</div>
    </div>
  );
}
