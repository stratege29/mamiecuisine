import {
  Entity,
  PrimaryGeneratedColumn,
  Column,
  CreateDateColumn,
  Index,
} from 'typeorm';

@Entity('suspicious_activities')
@Index(['player_id', 'created_at'])
export class SuspiciousActivity {
  @PrimaryGeneratedColumn('uuid')
  id: string;

  @Column({ type: 'uuid' })
  player_id: string;

  @Column({ type: 'text' })
  activity_type: string; // 'speed_hack', 'score_impossible', 'rate_abuse', 'pattern_suspicious'

  @Column({ type: 'jsonb' })
  details: Record<string, any>;

  @Column({ type: 'int', default: 0 })
  severity: number; // 0=info, 1=warning, 2=critical

  @CreateDateColumn()
  created_at: Date;
}
