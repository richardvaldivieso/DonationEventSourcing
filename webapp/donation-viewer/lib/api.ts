import { Donation, DonationReadModel, StatsResponse } from './types';

const API_BASE_URL = process.env.NEXT_PUBLIC_API_URL || 'http://localhost:7155/api';

// Configure fetch options
const getFetchOptions = (): RequestInit => {
  return {
    cache: 'no-store',
    mode: 'cors',
    credentials: 'omit', // Changed to 'include' to match C# AllowCredentials()
    headers: {
      'Content-Type': 'application/json',
    },
  };
};

export const api = {
  // Get recent donations from Redis
  async getRecentDonations(): Promise<Donation[]> {
    try {
      console.log('Fetching from:', `${API_BASE_URL}/donations/recent`);
      const response = await fetch(`${API_BASE_URL}/donations/recent`, getFetchOptions());
      
      if (!response.ok) {
        console.error('Response not ok:', response.status, response.statusText);
        throw new Error(`Failed to fetch recent donations: ${response.status} ${response.statusText}`);
      }
      
      return response.json();
    } catch (error) {
      console.error('Fetch error:', error);
      throw error;
    }
  },

  // Search donations in Postgres
  async searchDonations(query?: string): Promise<DonationReadModel[]> {
    const url = query 
      ? `${API_BASE_URL}/donations/search?query=${encodeURIComponent(query)}`
      : `${API_BASE_URL}/donations/search`;
    
    const response = await fetch(url, getFetchOptions());
    
    if (!response.ok) {
      throw new Error('Failed to search donations');
    }
    
    return response.json();
  },

  // Get donation from Postgres by ID
  async getDonationById(id: string): Promise<DonationReadModel> {
    const response = await fetch(`${API_BASE_URL}/donations/postgres/${id}`, getFetchOptions());
    
    if (!response.ok) {
      throw new Error('Failed to fetch donation');
    }
    
    return response.json();
  },

  // Get stats
  async getStats(): Promise<StatsResponse> {
    const response = await fetch(`${API_BASE_URL}/donations/stats`, getFetchOptions());
    
    if (!response.ok) {
      throw new Error('Failed to fetch stats');
    }
    
    return response.json();
  },

  // SSE endpoint URL
  getStreamUrl(hours?: number): string {
    return hours 
      ? `${API_BASE_URL}/donations/stream?hours=${hours}`
      : `${API_BASE_URL}/donations/stream`;
  },
};