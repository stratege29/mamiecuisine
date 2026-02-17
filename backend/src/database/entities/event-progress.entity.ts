import {
  Entity,
  PrimaryGeneratedColumn,
  Column,
  ManyToOne,
  JoinColumn,
  UpdateDateColumn,
  Index,
} from 'typeorm';
import { Player } from './player.entity';
import { EventConfig } from './event-config.entity';

@Entity('event_progress')
@Index(['player_id', 'event_id'], { unique: true })
export class EventProgress {
  @PrimaryGeneratedColumn('uuid')
  id: string;

  @Column({ type: 'uuid' })
  player_id: string;

  @Column({ type: 'uuid' })
  event_id: string;

  @Column({ type: 'int', default: 0 })
  progress_value: number;

  @Column({ type: 'jsonb', default: [] })
  claimed_rewards: number[]; // array of reward day indices claimed

  @UpdateDateColumn()
  updated_at: Date;

  // Relations
  @ManyToOne(() => Player)
  @JoinColumn({ name: 'player_id' })
  player: Player;

  @ManyToOne(() => EventConfig)
  @JoinColumn({ name: 'event_id' })
  event: EventConfig;
}
