import {
  Entity,
  PrimaryGeneratedColumn,
  Column,
  OneToOne,
  JoinColumn,
  Index,
} from 'typeorm';
import { Player } from './player.entity';

@Entity('daily_rewards')
@Index(['player_id'], { unique: true })
export class DailyReward {
  @PrimaryGeneratedColumn('uuid')
  id: string;

  @Column({ type: 'uuid' })
  player_id: string;

  @Column({ type: 'int', default: 0 })
  current_streak: number; // 0-6

  @Column({ type: 'date', nullable: true })
  last_claim_date: Date;

  // Relations
  @OneToOne(() => Player)
  @JoinColumn({ name: 'player_id' })
  player: Player;
}
