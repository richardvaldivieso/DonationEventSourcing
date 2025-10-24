"use client";

import { useState, useEffect } from "react";
import DonationCard from "@/components/DonationCard";
import { api } from "@/lib/api";
import { DonationReadModel } from "@/lib/types";
import Link from "next/link";

export default function SearchPage() {
  const [donations, setDonations] = useState<DonationReadModel[]>([]);
  const [searchQuery, setSearchQuery] = useState("");
  const [isLoading, setIsLoading] = useState(false);

  useEffect(() => {
    searchDonations();
  }, []);

  const searchDonations = async (query?: string) => {
    setIsLoading(true);
    try {
      const data = await api.searchDonations(query || searchQuery);
      setDonations(data);
    } catch (error) {
      console.error("Search failed:", error);
    } finally {
      setIsLoading(false);
    }
  };

  const handleSearch = (e: React.FormEvent) => {
    e.preventDefault();
    searchDonations(searchQuery);
  };

  const quickSearch = (term: string) => {
    setSearchQuery(term);
    searchDonations(term);
  };

  return (
    <div className="min-h-screen bg-gray-50">
      <div className="container mx-auto px-4 py-8">
        <h1 className="text-4xl font-bold text-gray-900 mb-8">
          Search Donations
        </h1>

        {/* Search Form */}
        <div className="bg-white p-6 rounded-lg shadow-md mb-8">
          <form onSubmit={handleSearch} className="flex gap-4">
            <input
              type="text"
              value={searchQuery}
              onChange={(e) => setSearchQuery(e.target.value)}
              placeholder="Search by donor name, comment, or dedication..."
              className="flex-1 px-4 py-3 border border-gray-300 rounded-lg focus:outline-none focus:ring-2 focus:ring-blue-500 text-gray-900 placeholder-gray-500"
            />
            <button
              type="submit"
              disabled={isLoading}
              className="px-8 py-3 bg-blue-600 text-white rounded-lg hover:bg-blue-700 disabled:opacity-50 transition"
            >
              {isLoading ? "Searching..." : "Search"}
            </button>
            <button
              type="button"
              onClick={() => {
                setSearchQuery("");
                searchDonations("");
              }}
              className="px-6 py-3 bg-gray-200 text-gray-700 rounded-lg hover:bg-gray-300 transition"
            >
              Clear
            </button>
          </form>

          {/* Quick Search Buttons */}
          <div className="mt-4 flex gap-2 flex-wrap">
            <span className="text-sm text-gray-600">Quick search:</span>
            <button
              onClick={() => quickSearch("memory")}
              className="px-3 py-1 text-sm bg-purple-100 text-purple-700 rounded-full hover:bg-purple-200"
            >
              In Memory Of
            </button>
            <button
              onClick={() => quickSearch("honor")}
              className="px-3 py-1 text-sm bg-green-100 text-green-700 rounded-full hover:bg-green-200"
            >
              In Honor Of
            </button>
            <button
              onClick={() => quickSearch("graduation")}
              className="px-3 py-1 text-sm bg-blue-100 text-blue-700 rounded-full hover:bg-blue-200"
            >
              Graduation
            </button>
            <button
              onClick={() => quickSearch("birthday")}
              className="px-3 py-1 text-sm bg-pink-100 text-pink-700 rounded-full hover:bg-pink-200"
            >
              Birthday
            </button>
          </div>
        </div>

        {/* Results */}
        <div className="mb-4 text-gray-600">
          {donations.length} donation{donations.length !== 1 ? "s" : ""} found
        </div>

        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
          {donations.length === 0 ? (
            <div className="col-span-full text-center py-12 text-gray-500">
              {isLoading
                ? "Searching..."
                : "No donations found. Try a different search."}
            </div>
          ) : (
            donations.map((donation) => (
              <div key={donation.id} className="relative">
                <DonationCard donation={donation} />
                <Link
                  href={`/donations/${donation.id}/time-travel`}
                  className="absolute top-2 right-2 px-3 py-1 bg-blue-600 text-white text-sm rounded-full hover:bg-blue-700 transition"
                >
                  🕰️ Time Travel
                </Link>
              </div>
            ))
          )}
        </div>
      </div>
    </div>
  );
}
