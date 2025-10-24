"use client";

import { useState, useEffect, useRef, useCallback } from "react";
import DonationCard from "@/components/DonationCard";
import { api } from "@/lib/api";
import { Donation, DonationEvent } from "@/lib/types";

export default function LiveWallPage() {
  const [donations, setDonations] = useState<Donation[]>([]);
  const [liveEvents, setLiveEvents] = useState<DonationEvent[]>([]);
  const [isConnected, setIsConnected] = useState(false);
  const [replayHours, setReplayHours] = useState(2);
  const eventSourceRef = useRef<EventSource | null>(null);

  const loadRecentDonations = useCallback(async () => {
    try {
      const data = await api.getRecentDonations();
      setDonations(data);
    } catch (error) {
      console.error("Failed to load donations:", error);
    }
  }, []);

  const disconnectSSE = useCallback(() => {
    if (eventSourceRef.current) {
      eventSourceRef.current.close();
      eventSourceRef.current = null;
      setIsConnected(false);
    }
  }, []);

  // Load initial donations from Redis
  useEffect(() => {
    const loadData = async () => {
      try {
        const data = await api.getRecentDonations();
        setDonations(data);
      } catch (error) {
        console.error("Failed to load donations:", error);
      }
    };
    loadData();
  }, []);

  // Connect to SSE
  useEffect(() => {
    const setupSSE = () => {
      disconnectSSE();

      const eventSource = new EventSource(api.getStreamUrl(replayHours));
      eventSourceRef.current = eventSource;

      eventSource.onopen = () => {
        setIsConnected(true);
        console.log("SSE Connected");
      };

      eventSource.onmessage = (event) => {
        try {
          const data = JSON.parse(event.data);

          // Handle control messages
          if (data.type === "connected" || data.type === "live") {
            console.log(data.message);
            return;
          }

          // Add to live events feed
          setLiveEvents((prev) => [data, ...prev].slice(0, 20)); // Keep last 20

          // Refresh donations list on new donation created
          if (data.$type?.includes("DonationCreated")) {
            loadRecentDonations();
          }
        } catch (error) {
          console.error("SSE parse error:", error);
        }
      };

      eventSource.onerror = () => {
        setIsConnected(false);
        console.log("SSE Disconnected");
        eventSource.close();
      };
    };

    setupSSE();

    return () => {
      disconnectSSE();
    };
  }, [replayHours, loadRecentDonations, disconnectSSE]);

  return (
    <div className="min-h-screen bg-gray-50">
      <div className="container mx-auto px-4 py-8">
        <div className="flex items-center justify-between mb-8">
          <div>
            <h1 className="text-4xl font-bold text-gray-900">
              Live Donation Wall
            </h1>
            <p className="text-gray-600 mt-2">Real-time donation updates</p>
          </div>

          <div className="flex items-center gap-4">
            <div className="flex items-center gap-2">
              <span className="text-sm text-gray-600">Replay:</span>
              <select
                value={replayHours}
                onChange={(e) => setReplayHours(Number(e.target.value))}
                className="px-4 py-2 border border-gray-300 rounded-lg bg-white text-gray-900 focus:outline-none focus:ring-2 focus:ring-blue-500 cursor-pointer"
              >
                <option value={1} className="text-gray-900 bg-white">
                  Last 1 hour
                </option>
                <option value={2} className="text-gray-900 bg-white">
                  Last 2 hours
                </option>
                <option value={4} className="text-gray-900 bg-white">
                  Last 4 hours
                </option>
                <option value={8} className="text-gray-900 bg-white">
                  Last 8 hours
                </option>
              </select>
            </div>

            <div className="flex items-center gap-2">
              <div
                className={`w-3 h-3 rounded-full ${
                  isConnected ? "bg-green-500" : "bg-red-500"
                }`}
              />
              <span className="text-sm text-gray-600">
                {isConnected ? "Connected" : "Disconnected"}
              </span>
            </div>
          </div>
        </div>

        {/* Live Events Stream */}
        {liveEvents.length > 0 && (
          <div className="mb-8 p-4 bg-blue-50 border border-blue-200 rounded-lg">
            <h2 className="text-lg font-semibold text-blue-900 mb-3">
              📡 Live Events
            </h2>
            <div className="space-y-2 max-h-60 overflow-y-auto">
              {liveEvents.map((event, index) => (
                <div
                  key={index}
                  className="text-sm p-2 bg-white rounded border border-blue-100"
                >
                  <span className="font-mono text-blue-600">
                    {new Date(event.occurredAt).toLocaleTimeString()}
                  </span>
                  {" - "}
                  <span className="font-semibold text-gray-800">
                    {event.$type?.split(".").pop() || "Event"}
                  </span>
                  {event.donorName && (
                    <span className="text-gray-700"> - {event.donorName}</span>
                  )}
                  {event.amount && (
                    <span className="text-green-600 font-medium">
                      {" "}
                      (${event.amount})
                    </span>
                  )}
                  {event.comment && (
                    <span className="text-gray-600">
                      {" "}
                      - &ldquo;{event.comment}&rdquo;
                    </span>
                  )}
                </div>
              ))}
            </div>
          </div>
        )}

        {/* Donations Grid */}
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
          {donations.length === 0 ? (
            <div className="col-span-full text-center py-12 text-gray-500">
              No donations yet. Waiting for donations...
            </div>
          ) : (
            donations.map((donation) => (
              <DonationCard key={donation.id} donation={donation} />
            ))
          )}
        </div>
      </div>
    </div>
  );
}
