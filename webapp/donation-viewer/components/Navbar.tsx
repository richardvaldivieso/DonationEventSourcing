import Link from "next/link";

export default function Navbar() {
  return (
    <nav className="bg-blue-600 text-white shadow-lg">
      <div className="container mx-auto px-4">
        <div className="flex items-center justify-between h-16">
          <Link href="/" className="text-xl font-bold">
            Donation Tracker
          </Link>

          <div className="flex space-x-4">
            <Link
              href="/live"
              className="px-4 py-2 rounded hover:bg-blue-700 transition"
            >
              Live Wall
            </Link>
            <Link
              href="/search"
              className="px-4 py-2 rounded hover:bg-blue-700 transition"
            >
              Search
            </Link>
          </div>
        </div>
      </div>
    </nav>
  );
}
