import {
  Entity,
  PrimaryGeneratedColumn,
  Column,
  UpdateDateColumn,
  Index,
} from 'typeorm';

@Entity('remote_configs')
@Index(['config_key'], { unique: true })
export class RemoteConfig {
  @PrimaryGeneratedColumn('uuid')
  id: string;

  @Column({ type: 'text' })
  config_key: string; // e.g., "game_balance", "feature_flags"

  @Column({ type: 'jsonb' })
  config_value: Record<string, any>;

  @Column({ type: 'int', default: 1 })
  version: number;

  @UpdateDateColumn()
  updated_at: Date;
}
