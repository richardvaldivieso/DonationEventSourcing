export interface Donation {
    id: string;
    donor_name: string;
    amount: string;
    donation_type: string;
    comment?: string;
    is_special: boolean;
    is_cancelled: boolean;
    created_at: string;
    last_event_version: number;
  }
  
  export interface DonationReadModel {
    id: string;
    donorName: string;
    donorEmail?: string;
    amount: number;
    donationType: string;
    comment?: string;
    commentType?: string;
    dedicatedTo?: string;
    isSpecial: boolean;
    isCancelled: boolean;
    cancellationReason?: string;
    externalTransactionId?: string;
    createdAt: string;
    cancelledAt?: string;
    lastEventVersion: number;
    searchText: string;
  }
  
  export interface DonationEvent {
    $type?: string;
    donationId: string;
    occurredAt: string;
    version: number;
    donorName?: string;
    amount?: number;
    comment?: string;
    reason?: string;
  }
  
  export interface StatsResponse {
    redis_donations: number;
    postgres_total: number;
    postgres_active: number;
    postgres_cancelled: number;
    postgres_special: number;
  }